using ConsultaMaisAPI.Cli;
using ConsultaMaisAPI.Data;
using ConsultaMaisAPI.HandlerExceptions;
using ConsultaMaisAPI.Repositories;
using ConsultaMaisAPI.Repositories.Interfaces;
using ConsultaMaisAPI.Services.Email;
using ConsultaMaisAPI.Services.FinancialAnalysis;
using ConsultaMaisAPI.Hubs;
using ConsultaMaisAPI.Services.IA;
using ConsultaMaisAPI.Services.Interfaces;
using ConsultaMaisAPI.Services.Lembrete;
using ConsultaMaisAPI.Services.Senha;
using ConsultaMaisAPI.Services.SqlInjection;
using ConsultaMaisAPI.Services.Token;
using ConsultaMaisAPI.Services.ViaCep;
using ConsultaMaisAPI.Services.WhatsApp;
using Dapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Habilitar CORS: só é usado no desenvolvimento (front em localhost:4200 e API em localhost:5228).
// Em produção o front e a API ficam no mesmo domínio (o Caddy repassa /api para a API), então não há CORS.
var origensCors = builder.Configuration.GetSection("Cors:Origens").Get<string[]>()
    ?? ["http://localhost:3000", "http://localhost:4200"];
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowOrigin", policy =>
    {
        // AllowCredentials: exigido pelo SignalR (tempo real da tela de consultas) no desenvolvimento
        policy.WithOrigins(origensCors).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
    });
});

// A API fica atrás do Caddy (proxy reverso): usa o IP real do visitante (X-Forwarded-For), e não o IP do Caddy.
// A API não é publicada para fora do Docker, então só o Caddy consegue mandar esses headers.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// Rate limit nas rotas públicas de autenticação (login e recuperação de senha): no máximo 5 tentativas
// por minuto para cada IP, contra força bruta. Passou do limite → 429 Too Many Requests.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // Cadastro por convite (validar o link + cadastrar): um pouco mais folgado para quem erra um campo do formulário
    options.AddPolicy("convite", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.OnRejected = async (context, cancellationToken) =>
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { message = "Muitas tentativas. Aguarde um minuto e tente novamente." }, cancellationToken);
});

// Add services to the container.

// Valida SQL Injection em todos os POST e PUT
builder.Services.AddControllers(options => options.Filters.Add<SqlInjectionFilter>());
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Botão "Authorize" no Swagger para testar as rotas protegidas com o token do login
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Cole o token retornado por POST /Auth/login"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

// Sessão do usuário com JWT: valida assinatura, emissor, público e expiração do token
// e, em seguida, confere na tabela sessao se ele não foi revogado (logout/troca de senha)
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
    ?? throw new InvalidOperationException("Seção 'Jwt' não configurada no appsettings.json.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Mantém os nomes originais dos claims (sub, jti) em vez de convertê-los para URIs
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
        options.Events = new JwtBearerEvents
        {
            // WebSocket não envia o header Authorization: o cliente do SignalR manda o token em ?access_token=.
            // Só é aceito na rota do hub, para o token não aparecer em URLs das outras rotas.
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments(ConsultaHub.Rota))
                    context.Token = token;
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var authRepository = context.HttpContext.RequestServices.GetRequiredService<IAuthRepository>();
                if (!await authRepository.SessaoAtivaAsync(context.Principal!.Jti()))
                    context.Fail("Sessão encerrada.");
            }
        };
    });
// [Authorize] comum: só tokens de usuário (o token de desenvolvedor é recusado com 403).
// [Authorize(Policy = Politicas.Developer)]: só o token de desenvolvedor (POST /Usuario/convite, POST /Developer/logout).
builder.Services.AddAuthorization(options =>
{
    options.DefaultPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireAssertion(context => !context.User.EhDeveloper())
        .Build();
    options.AddPolicy(Politicas.Developer, policy => policy
        .RequireAuthenticatedUser()
        .RequireClaim(Politicas.ClaimTipo, Politicas.TipoDeveloper));
});

// Tempo real: avisa a tela de consultas quando o paciente confirma pelo link (Hubs/ConsultaHub.cs)
builder.Services.AddSignalR();

// Permite ao Dapper mapear colunas como fk_idUsuario para a propriedade FkIdUsuario
DefaultTypeMap.MatchNamesWithUnderscores = true;

// Conexão com o banco: a API apenas chama as procedures do ConsultaMais
builder.Services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();

builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IPacienteRepository, PacienteRepository>();
builder.Services.AddScoped<IConsultaRepository, ConsultaRepository>();
builder.Services.AddScoped<IAuthRepository, AuthRepository>();
builder.Services.AddScoped<IDeveloperRepository, DeveloperRepository>();
builder.Services.AddTransient<IEmailService, EmailService>();
builder.Services.AddTransient<ISqlInjectionService, SqlInjectionService>();
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddSingleton<ISenhaService, SenhaService>();
builder.Services.AddSingleton<IFinancialAnalysis, FinancialAnalysis>();

// Cliente HTTP do ViaCEP: o AddHttpClient reaproveita as conexões e injeta o HttpClient já configurado no ViaCepService
builder.Services.AddHttpClient<IViaCepService, ViaCepService>(client =>
{
    client.BaseAddress = new Uri("https://viacep.com.br/");
    client.Timeout = TimeSpan.FromSeconds(5);
});

// Lembrete de consulta por WhatsApp: IA (Gemini) gera o texto e a Evolution API envia.
// Mesmo padrão do ViaCEP: cada serviço recebe um HttpClient já configurado.
builder.Services.AddHttpClient<IGeminiService, GeminiService>(client =>
{
    client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHttpClient<IWhatsAppService, EvolutionWhatsAppService>(client =>
{
    var baseUrl = builder.Configuration["Evolution:BaseUrl"] ?? "http://localhost:8080/";
    client.BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.Configure<LembreteSettings>(builder.Configuration.GetSection("Lembrete"));

// O worker é registrado como singleton para o LembreteController conseguir chamá-lo (endpoint de teste)
// e como HostedService para o ASP.NET iniciá-lo junto com a API e rodar em segundo plano.
builder.Services.AddSingleton<LembreteConsultaWorker>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<LembreteConsultaWorker>());

// Converte os erros das procedures (SIGNAL) em respostas HTTP
builder.Services.AddExceptionHandler<MySqlExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

switch (args.FirstOrDefault())
{
    case ConvidarCommand.Nome:
        Environment.ExitCode = await ConvidarCommand.ExecutarAsync(app.Services, args);
        return;
    case CriarUsuarioCommand.Nome:
        Environment.ExitCode = await CriarUsuarioCommand.ExecutarAsync(app.Services);
        return;
    case CriarDeveloperCommand.Nome:
        Environment.ExitCode = await CriarDeveloperCommand.ExecutarAsync(app.Services);
        return;
}

app.UseForwardedHeaders();
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Usar o CORS
app.UseCors("AllowOrigin");

// Em produção o HTTPS é feito pelo Caddy; a API recebe HTTP pela rede interna do Docker
if (app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ConsultaHub>(ConsultaHub.Rota);

app.Run();

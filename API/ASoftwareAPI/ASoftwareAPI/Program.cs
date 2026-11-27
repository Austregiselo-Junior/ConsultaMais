using ASoftwareVersaoFisioterapiaAPI.Data;
using ASoftwareVersaoFisioterapiaAPI.HandlerExceptions;
using ASoftwareVersaoFisioterapiaAPI.Repositories;
using ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces;
using ASoftwareVersaoFisioterapiaAPI.Services.Email;
using ASoftwareVersaoFisioterapiaAPI.Services.FinancialAnalysis;
using ASoftwareVersaoFisioterapiaAPI.Services.Interfaces;
using ASoftwareVersaoFisioterapiaAPI.Services.Senha;
using ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection;
using ASoftwareVersaoFisioterapiaAPI.Services.Token;
using ASoftwareVersaoFisioterapiaAPI.Services.ViaCep;
using Dapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Habilitar CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowOrigin", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:4200").AllowAnyHeader().AllowAnyMethod();
    });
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
            OnTokenValidated = async context =>
            {
                var authRepository = context.HttpContext.RequestServices.GetRequiredService<IAuthRepository>();
                if (!await authRepository.SessaoAtivaAsync(context.Principal!.Jti()))
                    context.Fail("Sessão encerrada.");
            }
        };
    });
builder.Services.AddAuthorization();

// Permite ao Dapper mapear colunas como fk_idUsuario para a propriedade FkIdUsuario
DefaultTypeMap.MatchNamesWithUnderscores = true;

// Conexão com o banco: a API apenas chama as procedures do ConsultaMais
builder.Services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();

builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IPacienteRepository, PacienteRepository>();
builder.Services.AddScoped<IConsultaRepository, ConsultaRepository>();
builder.Services.AddScoped<IAuthRepository, AuthRepository>();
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

// Converte os erros das procedures (SIGNAL) em respostas HTTP
builder.Services.AddExceptionHandler<MySqlExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Usar o CORS
app.UseCors("AllowOrigin");

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

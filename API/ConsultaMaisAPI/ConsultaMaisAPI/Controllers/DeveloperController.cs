using ConsultaMaisAPI.Cli;
using ConsultaMaisAPI.DTOs.Request;
using ConsultaMaisAPI.Repositories.Interfaces;
using ConsultaMaisAPI.Services.Interfaces;
using ConsultaMaisAPI.Services.Token;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ConsultaMaisAPI.Controllers
{
    /// <summary>
    /// Login do desenvolvedor (tabela developer). O token devolvido só vale nas rotas da política Developer,
    /// como POST /Usuario/convite; nas rotas dos usuários (pacientes, consultas...) ele é recusado com 403.
    /// A conta é criada por POST /Developer (só em Development) ou pelo terminal: dotnet run -- criar-developer
    /// </summary>
    [Route("[controller]")]
    [ApiController]
    public class DeveloperController : ControllerBase
    {
        private readonly IDeveloperRepository _developerRepository;
        private readonly ITokenService _tokenService;
        private readonly ISenhaService _senhaService;
        private readonly IWebHostEnvironment _ambiente;
        private readonly IUsuarioRepository _usuarioRepository;
        private readonly IConfiguration _configuration;
        private readonly IConsultaRepository _consultaRepository;

        public DeveloperController(IDeveloperRepository developerRepository, ITokenService tokenService,
            ISenhaService senhaService, IWebHostEnvironment ambiente, IUsuarioRepository usuarioRepository,
            IConfiguration configuration, IConsultaRepository consultaRepository)
        {
            _developerRepository = developerRepository;
            _tokenService = tokenService;
            _senhaService = senhaService;
            _ambiente = ambiente;
            _usuarioRepository = usuarioRepository;
            _configuration = configuration;
            _consultaRepository = consultaRepository;
        }

        /// <summary>
        /// Cadastra um desenvolvedor (sem login: é o primeiro passo do fluxo cadastrar → POST /Developer/login →
        /// POST /Usuario/convite). Só existe em Development (API local), como a rota de convite: em produção responde 404
        /// e o desenvolvedor é criado só pelo terminal do servidor (criar-developer).
        /// Login já usado → 409.
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        public async Task<ActionResult> PostCadastrar(DeveloperCadastroDTO request)
        {
            if (!_ambiente.IsDevelopment())
                return NotFound();

            var login = request.Login.Trim();
            var id = await _developerRepository.InsertAsync(login, _senhaService.GerarHash(request.Senha));
            return StatusCode(StatusCodes.Status201Created,
                new { idDeveloper = id, login, message = "Desenvolvedor cadastrado. Faça o login em POST /Developer/login." });
        }

        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        public async Task<ActionResult> PostLogin(DeveloperLoginRequestDTO request)
        {
            var developer = await _developerRepository.GetCredencialAsync(request.Login);
            if (developer is null || !_senhaService.Confere(developer.Senha, request.Senha))
            {
                await _developerRepository.RegistrarFalhaLoginAsync(request.Login);
                return Unauthorized(new { message = "Login ou senha inválidos" });
            }

            var jti = Guid.NewGuid().ToString();
            var minutos = _tokenService.ExpiresInMinutes;
            var expiraEm = DateTime.UtcNow.AddMinutes(minutos);
            await _developerRepository.AbrirSessaoAsync(developer.IdDeveloper, jti, minutos);

            return Ok(new
            {
                login = developer.Login,
                token = _tokenService.GenerateDeveloperToken(developer.IdDeveloper, developer.Login, jti, expiraEm),
                expiraEm
            });
        }

        /// <summary>
        /// Cria um convite e devolve o link de cadastro no corpo da resposta (texto puro), sem enviar e-mail.
        /// Só existe em Development (API local): em produção responde 404 e o convite continua sendo feito
        /// apenas pelo terminal do servidor (Cli/ConvidarCommand.cs).
        /// Exige o token de DESENVOLVEDOR (POST /Developer/login); token de usuário recebe 403.
        /// Fica neste controller (com a URL /Usuario/convite) porque o UsuarioController tem [Authorize] na classe,
        /// que recusa o token de desenvolvedor.
        /// </summary>
        [HttpPost("/Usuario/convite")]
        [Authorize(Policy = Politicas.Developer)]
        [Produces("text/plain")]
        public async Task<ActionResult<string>> PostConvite(ConviteRequestDTO request)
        {
            if (!_ambiente.IsDevelopment())
                return NotFound();

            var (token, link) = ConvidarCommand.NovoConvite(_configuration);
            // Já existe usuário com este e-mail → 409 (SIGNAL da procedure, tratado pelo MySqlExceptionHandler)
            await _usuarioRepository.CreateInviteAsync(request.Email.Trim(), token, ConvidarCommand.HorasValidade(_configuration));
            return Ok(link);
        }

        /// <summary>
        /// Apaga TODAS as consultas do banco (de todos os usuários), para limpar os dados de teste.
        /// Feita para uso apenas pelo Swagger: só existe em Development (em produção responde 404, e o Swagger
        /// também só é publicado em Development), exige o token de DESENVOLVEDOR (o token de usuário, usado
        /// pelo front, recebe 403) e não aparece em nenhum service do front.
        /// Fica neste controller (com a URL /Consulta/DeleteALL) pelo mesmo motivo do POST /Usuario/convite.
        /// </summary>
        [HttpDelete("/Consulta/DeleteALL")]
        [Authorize(Policy = Politicas.Developer)]
        public async Task<ActionResult> DeleteAllConsultations()
        {
            if (!_ambiente.IsDevelopment())
                return NotFound();

            var total = await _consultaRepository.DeleteAllAsync();
            return Ok(new { totalExcluidas = total, message = $"{total} consulta(s) excluída(s)." });
        }

        [HttpPost("logout")]
        [Authorize(Policy = Politicas.Developer)]
        public async Task<ActionResult> PostLogout()
        {
            await _developerRepository.LogoutAsync(User.Jti());
            return Ok(new { message = "Logout realizado." });
        }
    }
}

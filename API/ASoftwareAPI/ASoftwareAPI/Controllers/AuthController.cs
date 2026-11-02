using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;
using ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces;
using ASoftwareVersaoFisioterapiaAPI.Services.Cpf;
using ASoftwareVersaoFisioterapiaAPI.Services.Email;
using ASoftwareVersaoFisioterapiaAPI.Services.Token;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;

namespace ASoftwareVersaoFisioterapiaAPI.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthRepository _authRepository;
        private readonly IEmailService _emailService;
        private readonly ICpfService _cpfService;
        private readonly ITokenService _tokenService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthController> _logger;

        public AuthController(IAuthRepository authRepository, IEmailService emailService, ICpfService cpfService,
            ITokenService tokenService, IConfiguration configuration, ILogger<AuthController> logger)
        {
            _authRepository = authRepository;
            _emailService = emailService;
            _cpfService = cpfService;
            _tokenService = tokenService;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
        {
            var cpf = _cpfService.Validate(request.Cpf);
            if (!cpf.Valido)
                return BadRequest(new { message = cpf.Mensagem });

            request.Cpf = cpf.Cpf;

            var jti = Guid.NewGuid().ToString();
            var minutos = _tokenService.ExpiresInMinutes;
            var expiraEm = DateTime.UtcNow.AddMinutes(minutos);

            var usuario = await _authRepository.LoginAsync(request, jti, minutos);

            return Ok(new LoginResponse
            {
                IdUsuario = usuario.IdUsuario,
                Nome = usuario.Nome,
                Email = usuario.Email,
                Token = _tokenService.GenerateToken(usuario, jti, expiraEm),
                ExpiraEm = expiraEm
            });
        }

        [HttpPost("logout")]
        [Authorize]
        public async Task<ActionResult> Logout()
        {
            await _authRepository.LogoutAsync(User.Jti());
            return Ok(new { message = "Logout registrado." });
        }

        [HttpPost("recuperar-senha")]
        [AllowAnonymous]
        public async Task<ActionResult> RecuperarSenha(RecuperarSenhaRequest request)
        {
            var cpf = _cpfService.Validate(request.Cpf);
            if (!cpf.Valido)
                return BadRequest(new { message = cpf.Mensagem });

            request.Cpf = cpf.Cpf;

            var codigo = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            var minutos = _configuration.GetValue("RecuperacaoSenha:CodigoExpiraEmMinutos", 15);

            var nome = await _authRepository.RecuperarSenhaAsync(request, codigo, minutos);

            try
            {
                await _emailService.EnviarAsync(request.Email, "ASoftware - Recuperação de Senha",
                    MensagemRecuperacao(nome, codigo, minutos));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha ao enviar e-mail de recuperação de senha");
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { message = "Não foi possível enviar o e-mail. Tente novamente." });
            }

            return Ok(new { message = "Código de recuperação enviado para o e-mail cadastrado." });
        }

        [HttpPut("atualizar-senha")]
        [AllowAnonymous]
        public async Task<ActionResult> AtualizarSenha(AtualizarSenhaRequest request)
        {
            var cpf = _cpfService.Validate(request.Cpf);
            if (!cpf.Valido)
                return BadRequest(new { message = cpf.Mensagem });

            request.Cpf = cpf.Cpf;

            // Código, confirmação, tamanho mínimo e senha repetida são validados na procedure.
            // A trigger de troca de senha revoga todas as sessões abertas do usuário.
            await _authRepository.AtualizarSenhaAsync(request);
            return Ok(new { message = "Senha atualizada com sucesso." });
        }

        private static string MensagemRecuperacao(string nome, string codigo, int minutos) =>
            $"""
            Olá, {nome}!

            Recebemos uma solicitação de recuperação de senha da sua conta no ASoftware.

            Seu código de recuperação de senha é: {codigo}

            O código é válido por {minutos} minutos e pode ser usado apenas uma vez.
            Informe-o na tela de recuperação, junto com o seu CPF, para cadastrar uma nova senha.

            Se você não fez essa solicitação, ignore este e-mail: sua senha atual continua válida.

            Equipe ASoftware
            """;
    }
}

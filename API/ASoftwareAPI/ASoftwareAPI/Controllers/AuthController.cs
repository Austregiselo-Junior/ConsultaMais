using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;
using ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces;
using ASoftwareVersaoFisioterapiaAPI.Services.Interfaces;
using ASoftwareVersaoFisioterapiaAPI.Services.Token;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Cryptography;

namespace ASoftwareVersaoFisioterapiaAPI.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthRepository _authRepository;
        private readonly IEmailService _emailService;
        private readonly ITokenService _tokenService;
        private readonly ISenhaService _senhaService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthController> _logger;

        public AuthController(IAuthRepository authRepository, IEmailService emailService,
            ITokenService tokenService, ISenhaService senhaService, IConfiguration configuration, ILogger<AuthController> logger)
        {
            _authRepository = authRepository;
            _emailService = emailService;
            _tokenService = tokenService;
            _senhaService = senhaService;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        public async Task<ActionResult<LoginResponseDTO>> PostLogin(LoginRequestDTO request)
        {
            var jti = Guid.NewGuid().ToString();
            var minutos = _tokenService.ExpiresInMinutes;
            var expiraEm = DateTime.UtcNow.AddMinutes(minutos);

            var usuario = await _authRepository.GetCredencialAsync(request.Cpf);
            if (usuario is null || !_senhaService.Confere(usuario.Senha, request.Senha))
            {
                await _authRepository.RegistrarFalhaLoginAsync(request.Cpf);
                return Unauthorized(new { message = "CPF ou senha inválidos" });
            }

            await _authRepository.AbrirSessaoAsync(usuario.IdUsuario, jti, minutos);

            return Ok(new LoginResponseDTO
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
        public async Task<ActionResult> PostLogout()
        {
            await _authRepository.LogoutAsync(User.Jti());
            return Ok(new { message = "Logout requested." });
        }

        [HttpPost("recuperar-senha")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        public async Task<ActionResult> PostRecoverPassword(RecuperarSenhaRequestDTO request)
        {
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
        [EnableRateLimiting("auth")]
        public async Task<ActionResult> PutUpdatePassword(AtualizarSenhaRequestDTO request)
        {
            var senhaAtual = await _authRepository.ConferirCodigoAsync(request.Cpf, request.Codigo);
            if (_senhaService.Confere(senhaAtual, request.NovaSenha))
                return BadRequest(new { message = "A nova senha deve ser diferente da senha atual" });

            await _authRepository.AtualizarSenhaAsync(request.Cpf, request.Codigo, _senhaService.GerarHash(request.NovaSenha));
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

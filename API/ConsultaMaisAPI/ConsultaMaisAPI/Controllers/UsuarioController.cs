using ConsultaMaisAPI.DTOs.Request;
using ConsultaMaisAPI.Repositories.Interfaces;
using ConsultaMaisAPI.Services.Interfaces;
using ConsultaMaisAPI.Services.Token;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ConsultaMaisAPI.Controllers
{
    [Route("[controller]")]
    [ApiController]
    [Authorize]
    public class UsuarioController : ControllerBase
    {
        private readonly IUsuarioRepository _usuarioRepository;
        private readonly ISenhaService _senhaService;
        private int IdUsuario => User.IdUsuario();

        public UsuarioController(IUsuarioRepository usuarioRepository, ISenhaService senhaService)
        {
            _usuarioRepository = usuarioRepository;
            _senhaService = senhaService;
        }

        [HttpGet("{id:int}", Name = "ObterUsuario")]
        public async Task<ActionResult<GetUserByIdDTO>> GetById(int id)
        {
            if (id != IdUsuario)
                return AcessoNegado();

            var usuario = await _usuarioRepository.GetUserById(id);
            return (usuario is null) ? NotFound(new { message = "Usuario não encontrado." }) : Ok(usuario);
        }

        // Cadastro só por convite: o desenvolvedor roda "dotnet run -- convidar email@exemplo.com" (Cli/ConvidarCommand.cs),
        // a pessoa recebe o link /cadastro?convite=TOKEN por e-mail e a tela de cadastro usa as duas rotas abaixo.
        // POST /Usuario/convite (gerar o link pela API) fica no DeveloperController: aqui o [Authorize] da classe
        // recusa o token de desenvolvedor, e as duas regras juntas fariam a rota responder sempre 403.

        /// <summary>Etapa 1 (ao abrir o link): confere o convite e devolve o e-mail dele para a tela de cadastro.</summary>
        [HttpPost("convite/validar")]
        [AllowAnonymous]
        [EnableRateLimiting("convite")]
        public async Task<ActionResult> PostValidarConvite(ValidarConviteDTO request)
        {
            var email = await _usuarioRepository.GetInviteEmailAsync(request.Convite);
            return Ok(new { email });
        }

        /// <summary>Etapa 2: cria a conta com o e-mail do convite e invalida o convite (uso único).</summary>
        [HttpPost]
        [AllowAnonymous]
        [EnableRateLimiting("convite")]
        public async Task<ActionResult<int>> Post(RegisterByInviteDTO request)
        {
            var id = await _usuarioRepository.RegisterByInviteAsync(request, _senhaService.GerarHash(request.Senha));
            var usuario = await _usuarioRepository.GetUserById(id);
            return new CreatedAtRouteResult("ObterUsuario", new { id }, usuario);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult> Put(int id, UpdateUserDTO request)
        {
            if (id != IdUsuario)
                return AcessoNegado();

            if (await _usuarioRepository.GetUserById(id) is null)
                return NotFound(new { message = "Usuario não encontrado." });

            await _usuarioRepository.UpdateUserAsync(id, request);
            return Ok();
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Delete(int id)
        {
            if (id != IdUsuario)
                return AcessoNegado();

            await _usuarioRepository.DeleteUserAsync(id);
            return Ok(new { message = "Usuario excluído com sucesso." });
        }

        [HttpGet("{id:int}/QtdPacientes")]
        public async Task<ActionResult> GetQtdPacientes(int id)
        {
            if (id != IdUsuario)
                return AcessoNegado();

            return Ok(new { quantidade = await _usuarioRepository.GetPatientCountByUser(id) });
        }

        private ObjectResult AcessoNegado() =>
            StatusCode(StatusCodes.Status403Forbidden, new { message = "Acesso permitido apenas aos dados do usuário logado." });
    }
}

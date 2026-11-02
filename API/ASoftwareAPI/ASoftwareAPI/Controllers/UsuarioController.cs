using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;
using ASoftwareVersaoFisioterapiaAPI.Model;
using ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces;
using ASoftwareVersaoFisioterapiaAPI.Services.Cpf;
using ASoftwareVersaoFisioterapiaAPI.Services.Token;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASoftwareVersaoFisioterapiaAPI.Controllers
{
    [Route("[controller]")]
    [ApiController]
    [Authorize]
    public class UsuarioController : ControllerBase
    {
        private readonly IUsuarioRepository _usuarioRepository;
        private readonly ICpfService _cpfService;

        public UsuarioController(IUsuarioRepository usuarioRepository, ICpfService cpfService)
        {
            _usuarioRepository = usuarioRepository;
            _cpfService = cpfService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Usuario>>> Get()
        {
            return Ok(await _usuarioRepository.GetAllAsync());
        }

        [HttpGet("{id:int}", Name = "ObterUsuario")]
        public async Task<ActionResult<Usuario>> GetById(int id)
        {
            if (id != User.IdUsuario())
                return AcessoNegado();

            var usuario = await _usuarioRepository.GetByIdAsync(id);
            return (usuario is null) ? NotFound(new { message = "Usuario não encontrado." }) : Ok(usuario);
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult<Usuario>> Post(UsuarioCreateRequest request)
        {
            var cpf = _cpfService.Validate(request.Cpf);
            if (!cpf.Valido)
                return BadRequest(new { message = cpf.Mensagem });

            request.Cpf = cpf.Cpf;

            var id = await _usuarioRepository.InsertAsync(request);
            var usuario = await _usuarioRepository.GetByIdAsync(id);
            return new CreatedAtRouteResult("ObterUsuario", new { id }, usuario);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<Usuario>> Put(int id, UsuarioUpdateRequest request)
        {
            if (id != User.IdUsuario())
                return AcessoNegado();

            // AtualizarUsuario não valida existência, então verificamos antes
            if (await _usuarioRepository.GetByIdAsync(id) is null)
                return NotFound(new { message = "Usuario não encontrado." });

            await _usuarioRepository.UpdateAsync(id, request);
            return Ok(await _usuarioRepository.GetByIdAsync(id));
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Delete(int id)
        {
            if (id != User.IdUsuario())
                return AcessoNegado();

            // A procedure valida a existência e a trigger remove pacientes, consultas e sessões
            await _usuarioRepository.DeleteAsync(id);
            return Ok(new { message = "Usuario excluído com sucesso." });
        }

        [HttpGet("{id:int}/QtdPacientes")]
        public async Task<ActionResult> GetQtdPacientes(int id)
        {
            if (id != User.IdUsuario())
                return AcessoNegado();

            return Ok(new { quantidade = await _usuarioRepository.GetQtdPacientesAsync(id) });
        }

        [HttpGet("{id:int}/ProximasConsultas")]
        public async Task<ActionResult<IEnumerable<ProximaConsultaItem>>> GetProximasConsultas(int id)
        {
            if (id != User.IdUsuario())
                return AcessoNegado();

            return Ok(await _usuarioRepository.GetProximasConsultasAsync(id));
        }

        private ObjectResult AcessoNegado() =>
            StatusCode(StatusCodes.Status403Forbidden, new { message = "Acesso permitido apenas aos dados do usuário logado." });
    }
}

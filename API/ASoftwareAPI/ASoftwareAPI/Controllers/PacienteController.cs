using ASoftwareVersaoFisioterapiaAPI.Model;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;
using ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces;
using ASoftwareVersaoFisioterapiaAPI.Services.Cpf;
using ASoftwareVersaoFisioterapiaAPI.Services.Token;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASoftwareVersaoFisioterapiaAPI.Controllers
{
    // Exige token; todas as operações ficam restritas aos pacientes do usuário logado
    [Route("[controller]")]
    [ApiController]
    [Authorize]
    public class PacienteController : ControllerBase
    {
        private readonly IPacienteRepository _pacienteRepository;
        private readonly ICpfService _cpfService;

        public PacienteController(IPacienteRepository pacienteRepository, ICpfService cpfService)
        {
            _pacienteRepository = pacienteRepository;
            _cpfService = cpfService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Paciente>>> Get()
        {
            return Ok(await _pacienteRepository.GetAllAsync(User.IdUsuario()));
        }

        [HttpGet("TabelaSimples")]
        public async Task<ActionResult<IEnumerable<TabelaSimplesItem>>> GetTabelaSimples()
        {
            return Ok(await _pacienteRepository.GetTabelaSimplesAsync(User.IdUsuario()));
        }

        [HttpGet("{id:int}", Name = "ObterPaciente")]
        public async Task<ActionResult<Paciente>> GetById(int id)
        {
            var paciente = await _pacienteRepository.GetByIdAsync(id, User.IdUsuario());
            return (paciente is null) ? NotFound(new { message = "Paciente não encontrado." }) : Ok(paciente);
        }

        [HttpGet("{id:int}/QtdConsultas")]
        public async Task<ActionResult> GetQtdConsultas(int id)
        {
            return Ok(new { quantidade = await _pacienteRepository.GetQtdConsultasAsync(id, User.IdUsuario()) });
        }

        [HttpPost]
        public async Task<ActionResult<Paciente>> Post(PacienteCreateRequest request)
        {
            var cpf = _cpfService.Validate(request.Cpf);
            if (!cpf.Valido)
                return BadRequest(new { message = cpf.Mensagem });

            request.Cpf = cpf.Cpf;

            var idUsuario = User.IdUsuario();
            var id = await _pacienteRepository.InsertAsync(request, idUsuario);
            var paciente = await _pacienteRepository.GetByIdAsync(id, idUsuario);
            return new CreatedAtRouteResult("ObterPaciente", new { id }, paciente);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<Paciente>> Put(int id, PacienteUpdateRequest request)
        {
            var idUsuario = User.IdUsuario();

            // AtualizarPaciente não valida existência, então verificamos antes (paciente de outro usuário = 404)
            if (await _pacienteRepository.GetByIdAsync(id, idUsuario) is null)
                return NotFound(new { message = "Paciente não encontrado." });

            await _pacienteRepository.UpdateAsync(id, idUsuario, request);
            return Ok(await _pacienteRepository.GetByIdAsync(id, idUsuario));
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Delete(int id)
        {
            // A procedure valida a existência/dono e a trigger remove as consultas do paciente
            await _pacienteRepository.DeleteAsync(id, User.IdUsuario());
            return Ok(new { message = "Paciente excluído com sucesso." });
        }
    }
}

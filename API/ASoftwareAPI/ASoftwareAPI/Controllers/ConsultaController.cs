using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;
using ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces;
using ASoftwareVersaoFisioterapiaAPI.Services.Token;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASoftwareVersaoFisioterapiaAPI.Controllers
{
    [Route("[controller]")]
    [ApiController]
    [Authorize]
    public class ConsultaController : ControllerBase
    {
        private readonly IConsultaRepository _consultaRepository;
        private int IdUsuario => User.IdUsuario();

        public ConsultaController(IConsultaRepository consultaRepository)
        {
            _consultaRepository = consultaRepository;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<GetAllConsultationTableDetailsDTO>>> GetDataTableDetails()
        {
            return Ok(await _consultaRepository.GetAllConsultationDetail(IdUsuario));
        }

        [HttpGet("GetTableData")]
        public async Task<ActionResult<IEnumerable<GetAllConsultationsTableDTO>>> GetDataTable()
        {
            return Ok(await _consultaRepository.GetAllConsultationsTable(IdUsuario));
        }

        [HttpGet("{id:int}/Valor")]
        public async Task<ActionResult> GetConsultationValue(int id)
        {
            return Ok(new { valorConsulta = await _consultaRepository.GetConsultationValue(id, IdUsuario) });
        }

        [HttpPost]
        public async Task<ActionResult> PostDataConsultation(CreateConsultationsDTO request)
        {
            var id = await _consultaRepository.InsertConsultation(request, IdUsuario);
            return StatusCode(StatusCodes.Status201Created, new { idConsulta = id, message = "Consulta agendada com sucesso." });
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult> PutDataConsulation(int id, UpdateConsultationsDTO request)
        {
            await _consultaRepository.UpdateAsync(id, IdUsuario, request);
            return Ok(new { message = "Consulta atualizada com sucesso." });
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult> DeleteDataConsulation(int id)
        {
            await _consultaRepository.DeleteAsync(id, IdUsuario);
            return Ok(new { message = "Consulta excluída com sucesso." });
        }
    }
}

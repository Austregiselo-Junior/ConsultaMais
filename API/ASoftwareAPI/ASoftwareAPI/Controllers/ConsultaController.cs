using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.Model;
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

        public ConsultaController(IConsultaRepository consultaRepository)
        {
            _consultaRepository = consultaRepository;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Consulta>>> Get()
        {
            return Ok(await _consultaRepository.GetAllAsync(User.IdUsuario()));
        }

        [HttpPost]
        public async Task<ActionResult> Post(ConsultaCreateRequest request)
        {
            var id = await _consultaRepository.InsertAsync(request, User.IdUsuario());
            return StatusCode(StatusCodes.Status201Created, new { idConsulta = id, message = "Consulta agendada com sucesso." });
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult> Put(int id, ConsultaUpdateRequest request)
        {
            await _consultaRepository.UpdateAsync(id, User.IdUsuario(), request);
            return Ok(new { message = "Consulta atualizada com sucesso." });
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Delete(int id)
        {
            await _consultaRepository.DeleteAsync(id, User.IdUsuario());
            return Ok(new { message = "Consulta excluída com sucesso." });
        }
    }
}

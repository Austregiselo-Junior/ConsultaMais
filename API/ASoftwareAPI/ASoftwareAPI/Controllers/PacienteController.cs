using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces;
using ASoftwareVersaoFisioterapiaAPI.Services.Token;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASoftwareVersaoFisioterapiaAPI.Controllers
{
    [Route("[controller]")]
    [ApiController]
    [Authorize]
    public class PacienteController : ControllerBase
    {
        private readonly IPacienteRepository _pacienteRepository;
        private int IdUsuario => User.IdUsuario();

        public PacienteController(IPacienteRepository pacienteRepository)
        {
            _pacienteRepository = pacienteRepository;
        }

        [HttpPost]
        public async Task<ActionResult> InsertPatient(InsertPatientDTO request)
        {
            var id = await _pacienteRepository.InsertPatient(request, IdUsuario);
            return StatusCode(StatusCodes.Status201Created, new { idPaciente = id, message = "Paciente cadastrado com sucesso." });
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult> UpdatePatient(int id, PacienteUpdateDTO request)
        {
            await _pacienteRepository.UpdatePatient(id, IdUsuario, request);
            return Ok();
        }

        [HttpPatch("{id:int}/StatusPagamento")]
        public async Task<ActionResult> SetPaymentStatus(int id, PatientPaymentStatusDTO request)
        {
            var status = await _pacienteRepository.SetPatientPaymentStatus(id, IdUsuario, request.Regular!.Value);
            return Ok(new { statusPagamento = status });
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult> DeletePatient(int id)
        {
            await _pacienteRepository.DeletePatient(id, IdUsuario);
            return Ok(new { message = "Paciente excluído com sucesso." });
        }
    }
}

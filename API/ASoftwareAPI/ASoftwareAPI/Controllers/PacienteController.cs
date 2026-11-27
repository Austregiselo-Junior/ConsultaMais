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

        // Não há POST nem PUT aqui: o paciente é cadastrado e editado junto com a consulta,
        // em POST /Consulta (InsertConsultation → InsertPatient) e PUT /Consulta/{id}
        // (UpdateConsultationById → UpdatePatient), cada um numa única transação.

        [HttpPatch("{id:int}/StatusPagamento")]
        public async Task<ActionResult> SetPaymentStatus(int id, PatientPaymentStatusDTO request)
        {
            var status = await _pacienteRepository.SetPatientPaymentStatus(id, IdUsuario, request.Adimplente!.Value);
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

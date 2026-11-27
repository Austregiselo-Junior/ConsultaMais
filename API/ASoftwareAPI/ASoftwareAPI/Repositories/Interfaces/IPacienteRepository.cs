using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;

namespace ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces
{
    public interface IPacienteRepository
    {
        Task DeletePatient(int id, int idUsuario);
        Task<string> SetPatientPaymentStatus(int id, int idUsuario, bool adimplente);
    }
}

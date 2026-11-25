using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;

namespace ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces
{
    public interface IPacienteRepository
    {
        Task<int> InsertPatient(InsertPatientDTO paciente, int idUsuario);
        Task UpdatePatient(int id, int idUsuario, PacienteUpdateDTO paciente);
        Task DeletePatient(int id, int idUsuario);
        Task<string> SetPatientPaymentStatus(int id, int idUsuario, bool regular);
    }
}

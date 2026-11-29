using ConsultaMaisAPI.DTOs.Request;

namespace ConsultaMaisAPI.Repositories.Interfaces
{
    public interface IPacienteRepository
    {
        Task DeletePatient(int id, int idUsuario);
        Task<string> SetPatientPaymentStatus(int id, int idUsuario, bool adimplente);
    }
}

using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;

namespace ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces
{
    public interface IConsultaRepository
    {
        Task<IEnumerable<GetAllConsultationTableDetailsDTO>> GetAllConsultationDetail(int idUsuario);
        Task<IEnumerable<GetAllConsultationsTableDTO>> GetAllConsultationsTable(int idUsuario);
        Task<int> InsertConsultation(CreateConsultationsDTO consulta, int idUsuario);
        Task UpdateAsync(int id, int idUsuario, UpdateConsultationsDTO consulta);
        Task DeleteAsync(int id, int idUsuario);
        Task<decimal> GetConsultationValue(int id, int idUsuario);
    }
}

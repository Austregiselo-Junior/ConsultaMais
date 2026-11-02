using ASoftwareVersaoFisioterapiaAPI.Model;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;

namespace ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces
{
    // Todas as operações recebem o id do usuário logado (vindo do token)
    public interface IConsultaRepository
    {
        Task<IEnumerable<Consulta>> GetAllAsync(int idUsuario);
        Task<int> InsertAsync(ConsultaCreateRequest consulta, int idUsuario);
        Task UpdateAsync(int id, int idUsuario, ConsultaUpdateRequest consulta);
        Task DeleteAsync(int id, int idUsuario);
    }
}

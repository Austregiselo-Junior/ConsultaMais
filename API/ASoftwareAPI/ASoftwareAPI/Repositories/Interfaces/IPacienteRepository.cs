using ASoftwareVersaoFisioterapiaAPI.Model;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;

namespace ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces
{
    // Todas as operações recebem o id do usuário logado (vindo do token)
    public interface IPacienteRepository
    {
        Task<IEnumerable<Paciente>> GetAllAsync(int idUsuario);
        Task<Paciente?> GetByIdAsync(int id, int idUsuario);
        Task<int> InsertAsync(PacienteCreateRequest paciente, int idUsuario);
        Task UpdateAsync(int id, int idUsuario, PacienteUpdateRequest paciente);
        Task DeleteAsync(int id, int idUsuario);
        Task<int> GetQtdConsultasAsync(int id, int idUsuario);
        Task<IEnumerable<TabelaSimplesItem>> GetTabelaSimplesAsync(int idUsuario);
    }
}

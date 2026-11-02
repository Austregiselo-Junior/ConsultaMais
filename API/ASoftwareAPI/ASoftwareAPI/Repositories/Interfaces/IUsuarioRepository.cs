using ASoftwareVersaoFisioterapiaAPI.Model;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;

namespace ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces
{
    public interface IUsuarioRepository
    {
        Task<IEnumerable<Usuario>> GetAllAsync();
        Task<Usuario?> GetByIdAsync(int id);
        Task<int> InsertAsync(UsuarioCreateRequest usuario);
        Task UpdateAsync(int id, UsuarioUpdateRequest usuario);
        Task DeleteAsync(int id);
        Task<int> GetQtdPacientesAsync(int id);
        Task<IEnumerable<ProximaConsultaItem>> GetProximasConsultasAsync(int id);
    }
}

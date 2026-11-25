using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;

namespace ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces
{
    public interface IUsuarioRepository
    {
        Task<GetUserByIdDTO?> GetUserById(int id);
        Task<int> InsertUserAsync(InsertUserDTO usuario, string senhaHash);
        Task UpdateUserAsync(int id, UpdateUserDTO usuario);
        Task DeleteUserAsync(int id);
        Task<int> GetPatientCountByUser(int id);
    }
}

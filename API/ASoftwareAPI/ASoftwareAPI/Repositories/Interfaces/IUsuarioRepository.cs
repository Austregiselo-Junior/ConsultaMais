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

        // Convite de cadastro (o token chega em texto e o banco guarda só o SHA2)
        Task CreateInviteAsync(string email, string token, int horas);
        /// <summary>E-mail do convite válido; o banco responde 404 se ele não existe, expirou ou já foi usado.</summary>
        Task<string> GetInviteEmailAsync(string token);
        Task<int> RegisterByInviteAsync(RegisterByInviteDTO usuario, string senhaHash);
    }
}

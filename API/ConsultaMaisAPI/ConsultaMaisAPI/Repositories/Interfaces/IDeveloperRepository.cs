using ConsultaMaisAPI.DTOs.Authorization;

namespace ConsultaMaisAPI.Repositories.Interfaces
{
    /// <summary>Conta de desenvolvedor: separada dos usuários (profissionais), serve só para gerar convites.</summary>
    public interface IDeveloperRepository
    {
        Task<int> InsertAsync(string login, string senhaHash);
        Task<CredencialDeveloperDTO?> GetCredencialAsync(string login);
        Task RegistrarFalhaLoginAsync(string login);
        Task AbrirSessaoAsync(int idDeveloper, string jti, int minutos);
        Task LogoutAsync(string jti);
    }
}

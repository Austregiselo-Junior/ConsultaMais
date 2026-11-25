using ASoftwareVersaoFisioterapiaAPI.DTOs.Authorization;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;

namespace ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces
{
    public interface IAuthRepository
    {
        Task<CredencialLoginDTO?> GetCredencialAsync(string cpf);
        Task RegistrarFalhaLoginAsync(string cpf);
        Task AbrirSessaoAsync(int idUsuario, string jti, int minutos);
        Task<bool> SessaoAtivaAsync(string jti);
        Task LogoutAsync(string jti);
        Task<string> RecuperarSenhaAsync(RecuperarSenhaRequestDTO request, string codigo, int minutos);
        Task<string> ConferirCodigoAsync(string cpf, string codigo);
        Task AtualizarSenhaAsync(string cpf, string codigo, string novaSenhaHash);
    }
}

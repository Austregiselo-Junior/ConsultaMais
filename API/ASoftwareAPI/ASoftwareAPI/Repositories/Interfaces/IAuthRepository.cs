using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;

namespace ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces
{
    public interface IAuthRepository
    {
        Task<UsuarioLogado> LoginAsync(LoginRequest login, string jti, int minutos);
        Task<bool> SessaoAtivaAsync(string jti);
        Task LogoutAsync(string jti);
        Task<string> RecuperarSenhaAsync(RecuperarSenhaRequest request, string codigo, int minutos);
        Task AtualizarSenhaAsync(AtualizarSenhaRequest request);
    }
}

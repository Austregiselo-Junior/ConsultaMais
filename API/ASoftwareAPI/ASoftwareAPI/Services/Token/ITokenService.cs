using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;

namespace ASoftwareVersaoFisioterapiaAPI.Services.Token
{
    public interface ITokenService
    {
        int ExpiresInMinutes { get; }
        string GenerateToken(UsuarioLogado usuario, string jti, DateTime expiraEm);
    }
}

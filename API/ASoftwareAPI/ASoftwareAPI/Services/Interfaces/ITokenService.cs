using ASoftwareVersaoFisioterapiaAPI.DTOs.Authorization;

namespace ASoftwareVersaoFisioterapiaAPI.Services.Interfaces
{
    public interface ITokenService
    {
        int ExpiresInMinutes { get; }
        string GenerateToken(UsuarioLogadoDTO usuario, string jti, DateTime expiraEm);
    }
}

using ConsultaMaisAPI.DTOs.Authorization;

namespace ConsultaMaisAPI.Services.Interfaces
{
    public interface ITokenService
    {
        int ExpiresInMinutes { get; }
        string GenerateToken(UsuarioLogadoDTO usuario, string jti, DateTime expiraEm);
    }
}

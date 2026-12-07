using ConsultaMaisAPI.DTOs.Authorization;

namespace ConsultaMaisAPI.Services.Interfaces
{
    public interface ITokenService
    {
        int ExpiresInMinutes { get; }
        string GenerateToken(UsuarioLogadoDTO usuario, string jti, DateTime expiraEm);
        /// <summary>Token do desenvolvedor: claim "tipo" = "developer" (só vale nas rotas da política Developer).</summary>
        string GenerateDeveloperToken(int idDeveloper, string login, string jti, DateTime expiraEm);
    }
}

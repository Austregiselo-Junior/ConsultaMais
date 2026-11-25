using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace ASoftwareVersaoFisioterapiaAPI.Services.Token
{
    /// <summary>
    ///  Lê os dados da sessão a partir do token já validado pelo JwtBearer
    /// </summary>
    public static class ClaimsPrincipalExtensions
    {
        public static int IdUsuario(this ClaimsPrincipal user) =>
            int.Parse(user.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? throw new InvalidOperationException("Token sem o claim 'sub'."));

        public static string Jti(this ClaimsPrincipal user) =>
            user.FindFirstValue(JwtRegisteredClaimNames.Jti)
                ?? throw new InvalidOperationException("Token sem o claim 'jti'.");
    }
}

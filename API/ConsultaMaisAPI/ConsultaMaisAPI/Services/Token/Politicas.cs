using System.Security.Claims;

namespace ConsultaMaisAPI.Services.Token
{
    /// <summary>
    /// Separa os dois tipos de token. O token de desenvolvedor leva o claim "tipo" = "developer" e só vale nas rotas
    /// com [Authorize(Policy = Politicas.Developer)]. Nas demais rotas ([Authorize] comum) ele é recusado (403):
    /// sem isso, o "sub" do desenvolvedor seria lido como o id de um usuário e daria acesso aos pacientes dele.
    /// </summary>
    public static class Politicas
    {
        public const string Developer = "Developer";
        public const string ClaimTipo = "tipo";
        public const string TipoDeveloper = "developer";

        public static bool EhDeveloper(this ClaimsPrincipal user) => user.HasClaim(ClaimTipo, TipoDeveloper);
    }
}

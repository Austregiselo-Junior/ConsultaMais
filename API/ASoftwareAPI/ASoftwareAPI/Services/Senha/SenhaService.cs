using ASoftwareVersaoFisioterapiaAPI.Services.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace ASoftwareVersaoFisioterapiaAPI.Services.Senha
{
    public class SenhaService : ISenhaService
    {
        private static readonly object Usuario = new();
        private readonly PasswordHasher<object> _hasher = new();

        public string GerarHash(string senha) => _hasher.HashPassword(Usuario, senha);

        public bool Confere(string hash, string senha)
        {
            try
            {
                return _hasher.VerifyHashedPassword(Usuario, hash, senha) != PasswordVerificationResult.Failed;
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}

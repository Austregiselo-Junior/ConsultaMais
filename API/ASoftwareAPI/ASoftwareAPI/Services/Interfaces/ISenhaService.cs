namespace ASoftwareVersaoFisioterapiaAPI.Services.Interfaces
{
    /// <summary>
    /// Gera e confere o hash das senhas. O banco só recebe o hash, nunca a senha em texto puro.
    /// Usa o PasswordHasher do ASP.NET Core Identity: PBKDF2 com salt aleatório por senha.
    /// O formato do hash guarda o algoritmo e o número de iterações, então senhas iguais geram hashes diferentes.
    /// </summary>
    public interface ISenhaService
    {
        string GerarHash(string senha);
        bool Confere(string hash, string senha);
    }
}

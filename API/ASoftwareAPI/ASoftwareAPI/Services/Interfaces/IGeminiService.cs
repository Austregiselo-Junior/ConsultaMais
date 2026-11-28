namespace ASoftwareVersaoFisioterapiaAPI.Services.Interfaces
{
    public interface IGeminiService
    {
        /// <summary>Gera o texto do lembrete com a IA. Devolve null se a IA falhar (quem chama usa um texto padrão).</summary>
        Task<string?> GerarLembreteAsync(string primeiroNome, DateTime dataConsulta, string nomeProfissional,
            CancellationToken cancellationToken = default);
    }
}

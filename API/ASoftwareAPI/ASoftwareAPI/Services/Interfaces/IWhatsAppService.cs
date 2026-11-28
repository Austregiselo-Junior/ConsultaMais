namespace ASoftwareVersaoFisioterapiaAPI.Services.Interfaces
{
    public interface IWhatsAppService
    {
        /// <summary>Envia uma mensagem de texto. Devolve true se a Evolution API aceitou o envio.</summary>
        Task<bool> EnviarTextoAsync(string telefone, string texto, CancellationToken cancellationToken = default);
    }
}

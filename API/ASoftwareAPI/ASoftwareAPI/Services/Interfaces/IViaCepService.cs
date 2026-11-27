using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;

namespace ASoftwareVersaoFisioterapiaAPI.Services.Interfaces
{
    public interface IViaCepService
    {
        /// <summary>
        /// Consulta o CEP (8 dígitos, sem máscara) no ViaCEP.
        /// Retorna null quando o CEP não existe.
        /// </summary>
        Task<EnderecoResponseDTO?> BuscarAsync(string cep, CancellationToken cancellationToken = default);
    }
}

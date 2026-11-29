using ConsultaMaisAPI.DTOs.Response;

namespace ConsultaMaisAPI.Services.Interfaces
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

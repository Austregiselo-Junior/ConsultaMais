using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;
using ASoftwareVersaoFisioterapiaAPI.Services.Interfaces;

namespace ASoftwareVersaoFisioterapiaAPI.Services.ViaCep
{
    /// <summary>
    /// Consulta o endereço de um CEP na API pública do ViaCEP (https://viacep.com.br/).
    /// O HttpClient vem configurado do Program.cs (AddHttpClient), já com a BaseAddress e o timeout.
    /// </summary>
    public class ViaCepService : IViaCepService
    {
        private readonly HttpClient _httpClient;

        public ViaCepService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<EnderecoResponseDTO?> BuscarAsync(string cep, CancellationToken cancellationToken = default)
        {
            // GET https://viacep.com.br/ws/01001000/json/
            var resposta = await _httpClient.GetFromJsonAsync<ViaCepResponseDTO>($"ws/{cep}/json/", cancellationToken);

            // CEP com formato válido, mas que não existe: o ViaCEP responde 200 com { "erro": "true" }
            if (resposta is null || resposta.Erro is not null)
                return null;

            // Devolve só o que o sistema guarda (o resto do JSON do ViaCEP é descartado)
            return new EnderecoResponseDTO
            {
                Logradouro = resposta.Logradouro,
                Bairro = resposta.Bairro
            };
        }
    }
}

using ASoftwareVersaoFisioterapiaAPI.Services.Interfaces;

namespace ASoftwareVersaoFisioterapiaAPI.Services.WhatsApp
{
    public class EvolutionSettings
    {
        public string BaseUrl { get; set; } = "http://localhost:8080/";
        public string Instance { get; set; } = "asoftware";
        public string ApiKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// Envia mensagens pela Evolution API (servidor open source que mantém a sessão do WhatsApp aberta via QR Code).
    /// Em produção ela roda no mesmo docker-compose e é acessada só pela rede interna (http://evolution-api:8080).
    /// </summary>
    public class EvolutionWhatsAppService : IWhatsAppService
    {
        private readonly HttpClient _httpClient;
        private readonly EvolutionSettings _settings;
        private readonly ILogger<EvolutionWhatsAppService> _logger;

        public EvolutionWhatsAppService(HttpClient httpClient, IConfiguration configuration, ILogger<EvolutionWhatsAppService> logger)
        {
            _httpClient = httpClient;
            _settings = configuration.GetSection("Evolution").Get<EvolutionSettings>() ?? new EvolutionSettings();
            _logger = logger;
        }

        public async Task<bool> EnviarTextoAsync(string telefone, string texto, CancellationToken cancellationToken = default)
        {
            var numero = NormalizarTelefone(telefone);
            if (numero is null)
            {
                _logger.LogWarning("Telefone inválido para WhatsApp: {Telefone}", telefone);
                return false;
            }

            // POST {BaseUrl}message/sendText/{instancia}   body: { "number": "5583999999999", "text": "..." }
            using var request = new HttpRequestMessage(HttpMethod.Post, $"message/sendText/{_settings.Instance}")
            {
                Content = JsonContent.Create(new { number = numero, text = texto })
            };
            request.Headers.Add("apikey", _settings.ApiKey);

            try
            {
                using var resposta = await _httpClient.SendAsync(request, cancellationToken);
                if (resposta.IsSuccessStatusCode)
                    return true;

                _logger.LogWarning("Evolution API respondeu {Status}: {Corpo}", (int)resposta.StatusCode,
                    await resposta.Content.ReadAsStringAsync(cancellationToken));
                return false;
            }
            catch (Exception ex) when (ex is HttpRequestException
                || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
            {
                _logger.LogError(ex, "Evolution API indisponível em {BaseUrl}", _settings.BaseUrl);
                return false;
            }
        }

        /// <summary>
        /// Deixa só os dígitos e garante o código do país: "(83) 99999-9999" → "5583999999999".
        /// Com DDD (10 ou 11 dígitos) ganha o 55; se já começa com 55 (12 ou 13 dígitos) fica como está.
        /// </summary>
        public static string? NormalizarTelefone(string telefone)
        {
            var digitos = new string(telefone.Where(char.IsDigit).ToArray());

            if (digitos.Length is 10 or 11)
                return "55" + digitos;

            if (digitos.Length is 12 or 13 && digitos.StartsWith("55"))
                return digitos;

            return null;
        }
    }
}

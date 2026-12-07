using ConsultaMaisAPI.Services.Interfaces;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ConsultaMaisAPI.Services.IA
{
    public class GeminiSettings
    {
        public string Model { get; set; } = "gemini-3.5-flash-lite";
        public string ApiKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// Gera o texto do lembrete com o Google Gemini (free tier: chave criada em https://aistudio.google.com).
    /// Mesmo padrão do ViaCepService: o HttpClient vem configurado do Program.cs (AddHttpClient).
    /// LGPD: só vão para a IA o primeiro nome, a data/hora e o nome do profissional (nunca CPF ou endereço).
    /// </summary>
    public class GeminiService : IGeminiService
    {
        private static readonly CultureInfo PtBr = new("pt-BR");

        private readonly HttpClient _httpClient;
        private readonly GeminiSettings _settings;
        private readonly ILogger<GeminiService> _logger;

        public GeminiService(HttpClient httpClient, IConfiguration configuration, ILogger<GeminiService> logger)
        {
            _httpClient = httpClient;
            _settings = configuration.GetSection("Gemini").Get<GeminiSettings>() ?? new GeminiSettings();
            _logger = logger;
        }

        public async Task<string?> GerarLembreteAsync(string primeiroNome, DateTime dataConsulta, string nomeProfissional,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_settings.ApiKey))
            {
                _logger.LogWarning("Gemini:ApiKey não configurada; usando o texto padrão do lembrete.");
                return null;
            }

            var prompt = $"""
                Escreva uma mensagem curta e cordial de WhatsApp, em português do Brasil, lembrando {primeiroNome}
                da consulta com {nomeProfissional} amanhã, {dataConsulta.ToString("dddd, dd/MM", PtBr)}, às {dataConsulta:HH:mm}.
                Regras: no máximo 3 linhas; não invente endereço, valores ou qualquer dado que não foi informado;
                peça para a pessoa responder caso não possa comparecer; não inclua links (o link de confirmação
                é adicionado depois); responda apenas com o texto da mensagem.
                """;

            // POST https://generativelanguage.googleapis.com/v1beta/models/{modelo}:generateContent
            using var request = new HttpRequestMessage(HttpMethod.Post, $"v1beta/models/{_settings.Model}:generateContent")
            {
                Content = JsonContent.Create(new GeminiRequest([new GeminiContent([new GeminiPart(prompt)])]))
            };
            request.Headers.Add("x-goog-api-key", _settings.ApiKey);

            try
            {
                using var resposta = await _httpClient.SendAsync(request, cancellationToken);
                if (!resposta.IsSuccessStatusCode)
                {
                    // 429 = limite do free tier atingido; 400/403/404 = chave ou modelo inválido
                    _logger.LogWarning("Gemini respondeu {Status}: {Corpo}", (int)resposta.StatusCode,
                        await resposta.Content.ReadAsStringAsync(cancellationToken));
                    return null;
                }

                var corpo = await resposta.Content.ReadFromJsonAsync<GeminiResponse>(cancellationToken);
                var texto = corpo?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text?.Trim();
                return string.IsNullOrWhiteSpace(texto) ? null : texto;
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException
                || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
            {
                _logger.LogWarning(ex, "Falha ao chamar o Gemini; usando o texto padrão do lembrete.");
                return null;
            }
        }

        // Formato do JSON da API do Gemini (só os campos usados aqui)
        private record GeminiRequest([property: JsonPropertyName("contents")] GeminiContent[] Contents);
        private record GeminiContent([property: JsonPropertyName("parts")] GeminiPart[]? Parts);
        private record GeminiPart([property: JsonPropertyName("text")] string? Text);
        private record GeminiResponse([property: JsonPropertyName("candidates")] GeminiCandidate[]? Candidates);
        private record GeminiCandidate([property: JsonPropertyName("content")] GeminiContent? Content);
    }
}

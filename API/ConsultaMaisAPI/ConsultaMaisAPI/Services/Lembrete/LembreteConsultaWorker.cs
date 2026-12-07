using ConsultaMaisAPI.Repositories.Interfaces;
using ConsultaMaisAPI.Services.Interfaces;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;

namespace ConsultaMaisAPI.Services.Lembrete
{
    /// <summary>Situação do lembrete de uma consulta depois de um ciclo.</summary>
    public enum SituacaoLembrete
    {
        /// <summary>Enviado neste ciclo.</summary>
        Enviado,
        /// <summary>Já tinha sido enviado antes (ciclo automático ou chamada anterior): não é reenviado.</summary>
        JaAvisado,
        /// <summary>Não saiu (telefone inválido, Evolution fora do ar...): é tentado de novo no próximo ciclo.</summary>
        Falhou
    }

    /// <summary>Uma consulta de amanhã e o que aconteceu com o lembrete dela.</summary>
    public record ItemLembrete(int IdConsulta, int IdUsuario, string Paciente, DateTime DataConsulta, SituacaoLembrete Situacao);

    /// <summary>Resumo de um ciclo de lembretes: todas as consultas de amanhã (de todos os profissionais).</summary>
    public record ResultadoLembrete(IReadOnlyList<ItemLembrete> Itens);

    /// <summary>
    /// Serviço em segundo plano que roda junto com a API: a cada IntervaloMinutos verifica se já passou da
    /// HoraEnvio e envia o lembrete de WhatsApp das consultas de amanhã que ainda não foram avisadas.
    /// A coluna consulta.lembreteEnviado garante um único lembrete por consulta, mesmo se a API reiniciar.
    /// </summary>
    public class LembreteConsultaWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly LembreteSettings _settings;
        private readonly string _urlConfirmacao;
        private readonly ILogger<LembreteConsultaWorker> _logger;

        // Impede que o timer e o endpoint de teste enviem ao mesmo tempo (mensagens duplicadas)
        private readonly SemaphoreSlim _execucao = new(1, 1);

        public LembreteConsultaWorker(IServiceScopeFactory scopeFactory, IOptions<LembreteSettings> settings,
            IConfiguration configuration, ILogger<LembreteConsultaWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _settings = settings.Value;
            _urlConfirmacao = configuration["Confirmacao:UrlConfirmacao"] ?? "http://localhost:4200/confirmar";
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_settings.Ativo)
            {
                _logger.LogInformation("Lembrete de consultas desativado (Lembrete:Ativo = false).");
                return;
            }

            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(1, _settings.IntervaloMinutos)));
            do
            {
                try
                {
                    await ExecutarAsync(ignorarHorario: false, stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Banco fora do ar etc.: registra e tenta de novo no próximo ciclo, sem derrubar a API
                    _logger.LogError(ex, "Erro no ciclo de lembretes de consulta.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }

        /// <summary>Envia os lembretes pendentes das consultas de amanhã e devolve a situação de cada consulta.</summary>
        public async Task<ResultadoLembrete> ExecutarAsync(bool ignorarHorario, CancellationToken cancellationToken = default)
        {
            if (!ignorarHorario && DateTime.Now.TimeOfDay < _settings.HoraEnvio)
                return new ResultadoLembrete([]);

            await _execucao.WaitAsync(cancellationToken);
            try
            {
                // O worker é singleton e o repositório é scoped: cria um escopo novo a cada ciclo
                using var scope = _scopeFactory.CreateScope();
                var consultaRepository = scope.ServiceProvider.GetRequiredService<IConsultaRepository>();
                var gemini = scope.ServiceProvider.GetRequiredService<IGeminiService>();
                var whatsApp = scope.ServiceProvider.GetRequiredService<IWhatsAppService>();

                var amanha = DateOnly.FromDateTime(DateTime.Now.AddDays(1));
                var consultas = (await consultaRepository.GetConsultationsForReminder(amanha)).ToList();
                var itens = new List<ItemLembrete>();

                foreach (var consulta in consultas)
                {
                    ItemLembrete Item(SituacaoLembrete situacao) =>
                        new(consulta.IdConsulta, consulta.IdUsuario, consulta.Nome, consulta.DataConsulta, situacao);

                    // Já recebeu o lembrete: não reenvia, só entra no resumo
                    if (consulta.LembreteEnviado)
                    {
                        itens.Add(Item(SituacaoLembrete.JaAvisado));
                        continue;
                    }

                    var situacao = SituacaoLembrete.Falhou;
                    try
                    {
                        var primeiroNome = consulta.Nome.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                            .FirstOrDefault() ?? consulta.Nome;

                        // 1. Texto pela IA; se ela falhar, o lembrete sai com o texto padrão
                        var texto = await gemini.GerarLembreteAsync(primeiroNome, consulta.DataConsulta,
                                consulta.NomeProfissional, cancellationToken)
                            ?? TextoPadrao(primeiroNome, consulta.DataConsulta, consulta.NomeProfissional);

                        // 2. Link de confirmação: token novo a cada envio, gravado (como SHA2) ANTES de enviar,
                        //    para o link já funcionar quando a mensagem chegar. O link não passa pela IA.
                        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
                        await consultaRepository.SetConfirmationToken(consulta.IdConsulta, token);
                        texto += $"\n\nConfirme sua presença pelo link: {_urlConfirmacao}?token={token}";

                        // 3. Envia pelo WhatsApp e 4. só marca como enviado se a Evolution aceitou
                        if (await whatsApp.EnviarTextoAsync(consulta.Telefone, texto, cancellationToken))
                        {
                            await consultaRepository.MarkReminderSent(consulta.IdConsulta);
                            situacao = SituacaoLembrete.Enviado;
                            _logger.LogInformation("Lembrete enviado para a consulta {IdConsulta}.", consulta.IdConsulta);
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        // Uma consulta com problema não impede o envio das outras
                        _logger.LogError(ex, "Falha no lembrete da consulta {IdConsulta}.", consulta.IdConsulta);
                    }

                    itens.Add(Item(situacao));
                    await Task.Delay(TimeSpan.FromSeconds(_settings.PausaEntreEnviosSegundos), cancellationToken);
                }

                return new ResultadoLembrete(itens);
            }
            finally
            {
                _execucao.Release();
            }
        }

        private static string TextoPadrao(string primeiroNome, DateTime dataConsulta, string nomeProfissional) =>
            $"Olá, {primeiroNome}! Passando para lembrar da sua consulta com {nomeProfissional} amanhã, " +
            $"{dataConsulta:dd/MM}, às {dataConsulta:HH:mm}. Caso não possa comparecer, responda esta mensagem. Até lá!";
    }
}

namespace ASoftwareVersaoFisioterapiaAPI.Services.Lembrete
{
    public class LembreteSettings
    {
        /// <summary>Liga/desliga o envio automático (o endpoint de teste funciona mesmo desligado).</summary>
        public bool Ativo { get; set; } = true;

        /// <summary>A partir deste horário do dia anterior os lembretes começam a sair.</summary>
        public TimeSpan HoraEnvio { get; set; } = new(9, 0, 0);

        /// <summary>De quanto em quanto tempo o worker verifica se há lembretes pendentes.</summary>
        public int IntervaloMinutos { get; set; } = 15;

        /// <summary>Pausa entre uma mensagem e outra, para não parecer spam ao WhatsApp.</summary>
        public int PausaEntreEnviosSegundos { get; set; } = 5;
    }
}

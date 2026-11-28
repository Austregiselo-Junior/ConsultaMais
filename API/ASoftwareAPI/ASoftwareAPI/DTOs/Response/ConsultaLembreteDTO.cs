namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Response
{
    /// <summary>Consulta do dia para o lembrete de WhatsApp (procedure GetConsultationsForReminder).</summary>
    public class ConsultaLembreteDTO
    {
        public int IdConsulta { get; set; }
        /// <summary>Profissional dono da consulta (o endpoint de teste só mostra as consultas do usuário logado).</summary>
        public int IdUsuario { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Telefone { get; set; } = string.Empty;
        public DateTime DataConsulta { get; set; }
        public string NomeProfissional { get; set; } = string.Empty;
        /// <summary>true = o paciente já recebeu o lembrete (não é enviado de novo).</summary>
        public bool LembreteEnviado { get; set; }
    }
}

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Response
{
    // Retorno da procedure GetProximasConsultas
    public class ProximaConsultaItem
    {
        public int IdConsulta { get; set; }
        public string Paciente { get; set; } = string.Empty;
        public DateTime DataConsulta { get; set; }
        public int DuracaoMinutos { get; set; }
        public string Categoria { get; set; } = string.Empty;
        public string StatusPagamento { get; set; } = string.Empty;
        public decimal ValorConsulta { get; set; }
    }
}

namespace ASoftwareVersaoFisioterapiaAPI.Model
{
    public class Consulta
    {
        public int IdConsulta { get; set; }
        public DateTime DataConsulta { get; set; }
        public int DuracaoMinutos { get; set; }
        public string Categoria { get; set; } = string.Empty;
        public string StatusPagamento { get; set; } = string.Empty;
        public decimal ValorConsulta { get; set; }
        public decimal ValorPago { get; set; }
        public DateTime Vencimento { get; set; }
        public int FkIdUsuario { get; set; }
        public int FkIdPaciente { get; set; }
    }
}

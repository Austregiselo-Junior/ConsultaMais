namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Response
{
    public class GetAllConsultationsTableDTO
    {
        public int IdConsulta { get; set; }
        public int IdPaciente { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Telefone { get; set; } = string.Empty;
        public string Cpf { get; set; } = string.Empty;
        public DateTime DataConsulta { get; set; }
        public string StatusPagamento { get; set; } = string.Empty;
    }
}

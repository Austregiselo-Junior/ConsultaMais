namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    public class PacienteUpdateDTO
    {
        public string Nome { get; set; } = string.Empty;
        public string Telefone { get; set; } = string.Empty;
        public string Cep { get; set; } = string.Empty;
        public string StatusPagamento { get; set; } = string.Empty;
    }
}

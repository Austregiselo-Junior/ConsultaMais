namespace ASoftwareVersaoFisioterapiaAPI.Model
{
    public class Paciente
    {
        public int IdPaciente { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Telefone { get; set; } = string.Empty;
        public string Cpf { get; set; } = string.Empty;
        public int FkIdUsuario { get; set; }
    }
}

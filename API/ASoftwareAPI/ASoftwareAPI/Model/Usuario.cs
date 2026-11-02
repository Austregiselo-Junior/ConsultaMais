namespace ASoftwareVersaoFisioterapiaAPI.Model
{
    // Reflete o retorno de GetAllUsuario/GetByIdUsuario; a senha (hash) não é exposta.
    public class Usuario
    {
        public int IdUsuario { get; set; }
        public string Cpf { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public string Telefone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}

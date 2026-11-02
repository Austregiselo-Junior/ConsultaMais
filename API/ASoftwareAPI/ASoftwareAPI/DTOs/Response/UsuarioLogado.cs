namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Response
{
    // Retorno da procedure Login
    public class UsuarioLogado
    {
        public int IdUsuario { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}

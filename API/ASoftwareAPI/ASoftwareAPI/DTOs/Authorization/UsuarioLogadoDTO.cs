namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Authorization
{
    public class UsuarioLogadoDTO
    {
        public int IdUsuario { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}

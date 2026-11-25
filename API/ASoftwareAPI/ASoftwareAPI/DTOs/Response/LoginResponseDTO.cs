using ASoftwareVersaoFisioterapiaAPI.DTOs.Authorization;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Response
{
    public class LoginResponseDTO : UsuarioLogadoDTO
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiraEm { get; set; }
    }
}

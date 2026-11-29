using ConsultaMaisAPI.DTOs.Authorization;

namespace ConsultaMaisAPI.DTOs.Response
{
    public class LoginResponseDTO : UsuarioLogadoDTO
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiraEm { get; set; }
    }
}

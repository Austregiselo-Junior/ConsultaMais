namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Response
{
    // Retorno do POST /Auth/login: dados do usuário + token JWT da sessão
    public class LoginResponse : UsuarioLogado
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiraEm { get; set; }
    }
}

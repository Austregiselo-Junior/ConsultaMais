namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Authorization
{
    // Retorno da procedure GetLoginByCpf: dados do usuário + hash da senha, usado só dentro da API
    public class CredencialLoginDTO : UsuarioLogadoDTO
    {
        public string Senha { get; set; } = string.Empty;
    }
}

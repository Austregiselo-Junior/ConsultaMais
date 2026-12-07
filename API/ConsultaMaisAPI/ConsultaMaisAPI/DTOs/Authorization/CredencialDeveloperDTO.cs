namespace ConsultaMaisAPI.DTOs.Authorization
{
    // Retorno da procedure GetDeveloperLogin: dados do desenvolvedor + hash da senha, usado só dentro da API
    public class CredencialDeveloperDTO
    {
        public int IdDeveloper { get; set; }
        public string Login { get; set; } = string.Empty;
        public string Senha { get; set; } = string.Empty;
    }
}

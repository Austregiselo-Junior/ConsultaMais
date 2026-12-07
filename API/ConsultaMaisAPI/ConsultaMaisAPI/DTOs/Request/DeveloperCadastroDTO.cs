using ConsultaMaisAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ConsultaMaisAPI.DTOs.Request
{
    /// <summary>Cadastro de desenvolvedor (POST /Developer, só em Development). Mesmas regras do comando criar-developer.</summary>
    public class DeveloperCadastroDTO
    {
        [Required, StringLength(50, MinimumLength = 3), ValidarSqlInjection]
        public string Login { get; set; } = string.Empty;

        [Required, StringLength(64, MinimumLength = 8, ErrorMessage = "A senha deve ter de 8 a 64 caracteres."), ValidarSqlInjection]
        public string Senha { get; set; } = string.Empty;
    }
}

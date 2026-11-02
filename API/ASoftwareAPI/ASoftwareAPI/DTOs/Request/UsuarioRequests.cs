using ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    public class UsuarioCreateRequest
    {
        [Required, StringLength(15)]
        public string Cpf { get; set; } = string.Empty;

        [Required, StringLength(64, MinimumLength = 6, ErrorMessage = "A senha deve ter entre 6 e 64 caracteres"), IgnorarSqlInjection]
        public string Senha { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Nome { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string Telefone { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(100)]
        public string Email { get; set; } = string.Empty;
    }

    public class UsuarioUpdateRequest
    {
        [Required, StringLength(20)]
        public string Telefone { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(100)]
        public string Email { get; set; } = string.Empty;
    }
}

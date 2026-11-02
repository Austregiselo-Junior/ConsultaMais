using ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    public class LoginRequest
    {
        [Required, StringLength(15)]
        public string Cpf { get; set; } = string.Empty;

        [Required, StringLength(64), IgnorarSqlInjection]
        public string Senha { get; set; } = string.Empty;
    }

    public class RecuperarSenhaRequest
    {
        [Required, StringLength(15)]
        public string Cpf { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(100)]
        public string Email { get; set; } = string.Empty;
    }

    // Etapa 2 da recuperação: o código de 6 dígitos recebido por e-mail substitui a senha atual
    public class AtualizarSenhaRequest
    {
        [Required, StringLength(15)]
        public string Cpf { get; set; } = string.Empty;

        [Required, RegularExpression(@"^\d{6}$", ErrorMessage = "O código deve ter 6 dígitos")]
        public string Codigo { get; set; } = string.Empty;

        [Required, StringLength(64), IgnorarSqlInjection]
        public string NovaSenha { get; set; } = string.Empty;

        [Required, StringLength(64), IgnorarSqlInjection]
        public string Confirmacao { get; set; } = string.Empty;
    }
}

using ASoftwareVersaoFisioterapiaAPI.DTOs.BaseDTOs;
using ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    /// <summary>
    /// Cadastro pelo link de convite. Não tem e-mail: a conta é criada com o e-mail do convite,
    /// então quem recebeu o link não consegue cadastrar outro endereço.
    /// </summary>
    public class RegisterByInviteDTO : CpfRequestBaseDTO
    {
        [Required, ValidarSqlInjection]
        public string Convite { get; set; } = string.Empty;

        [Required, MinLength(6, ErrorMessage = "A senha deve ter no mínimo 6 caracteres"), ValidarSqlInjection]
        public string Senha { get; set; } = string.Empty;

        [Required, ValidarSqlInjection]
        public string Nome { get; set; } = string.Empty;

        [Required, ValidarSqlInjection]
        public string Telefone { get; set; } = string.Empty;
    }
}

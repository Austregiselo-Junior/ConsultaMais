using ASoftwareVersaoFisioterapiaAPI.DTOs.BaseDTOs;
using ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    public class AtualizarSenhaRequestDTO : CpfRequestBaseDTO
    {
        [Required, RegularExpression(@"^\d{6}$", ErrorMessage = "O código deve ter 6 dígitos")]
        public string Codigo { get; set; } = string.Empty;

        [Required, StringLength(64, MinimumLength = 6, ErrorMessage = "A nova senha deve ter no mínimo 6 caracteres"), ValidarSqlInjection]
        public string NovaSenha { get; set; } = string.Empty;

        [Required, StringLength(64), ValidarSqlInjection]
        [Compare(nameof(NovaSenha), ErrorMessage = "A confirmação não confere com a nova senha")]
        public string Confirmacao { get; set; } = string.Empty;
    }
}

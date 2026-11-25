using ASoftwareVersaoFisioterapiaAPI.DTOs.BaseDTOs;
using ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    public class InsertUserDTO : CpfRequestBaseDTO
    {
        [Required, ValidarSqlInjection]
        public string Senha { get; set; } = string.Empty;

        [Required, ValidarSqlInjection]
        public string Nome { get; set; } = string.Empty;

        [Required, ValidarSqlInjection]
        public string Telefone { get; set; } = string.Empty;

        [Required, EmailAddress, ValidarSqlInjection]
        public string Email { get; set; } = string.Empty;
    }
}

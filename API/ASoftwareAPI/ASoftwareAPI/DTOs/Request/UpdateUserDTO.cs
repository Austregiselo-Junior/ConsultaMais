using ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    public class UpdateUserDTO
    {
        [Required, ValidarSqlInjection]
        public string Telefone { get; set; } = string.Empty;

        [Required, EmailAddress, ValidarSqlInjection]
        public string Email { get; set; } = string.Empty;
    }
}

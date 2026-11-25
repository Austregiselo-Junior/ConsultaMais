using ASoftwareVersaoFisioterapiaAPI.DTOs.BaseDTOs;
using ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    public class RecuperarSenhaRequestDTO : CpfRequestBaseDTO
    {
        [Required, EmailAddress, StringLength(100), ValidarSqlInjection]
        public string Email { get; set; } = string.Empty;
    }
}

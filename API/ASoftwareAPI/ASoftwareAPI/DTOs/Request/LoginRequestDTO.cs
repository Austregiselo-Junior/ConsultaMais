using ASoftwareVersaoFisioterapiaAPI.DTOs.BaseDTOs;
using ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    public class LoginRequestDTO : CpfRequestBaseDTO
    {
        [Required, StringLength(64), ValidarSqlInjection]
        public string Senha { get; set; } = string.Empty;
    }
}

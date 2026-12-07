using ConsultaMaisAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ConsultaMaisAPI.DTOs.Request
{
    public class DeveloperLoginRequestDTO
    {
        [Required, StringLength(50, MinimumLength = 3), ValidarSqlInjection]
        public string Login { get; set; } = string.Empty;

        [Required, StringLength(64), ValidarSqlInjection]
        public string Senha { get; set; } = string.Empty;
    }
}

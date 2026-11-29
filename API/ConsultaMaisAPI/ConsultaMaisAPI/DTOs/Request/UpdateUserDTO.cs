using ConsultaMaisAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ConsultaMaisAPI.DTOs.Request
{
    public class UpdateUserDTO
    {
        [Required, ValidarSqlInjection]
        public string Telefone { get; set; } = string.Empty;

        [Required, EmailAddress, ValidarSqlInjection]
        public string Email { get; set; } = string.Empty;
    }
}

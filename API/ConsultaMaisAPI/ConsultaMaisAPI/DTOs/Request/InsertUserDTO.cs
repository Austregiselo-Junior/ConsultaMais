using ConsultaMaisAPI.DTOs.BaseDTOs;
using ConsultaMaisAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ConsultaMaisAPI.DTOs.Request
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

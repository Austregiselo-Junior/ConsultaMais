using ConsultaMaisAPI.DTOs.BaseDTOs;
using ConsultaMaisAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ConsultaMaisAPI.DTOs.Request
{
    public class RecuperarSenhaRequestDTO : CpfRequestBaseDTO
    {
        [Required, EmailAddress, StringLength(100), ValidarSqlInjection]
        public string Email { get; set; } = string.Empty;
    }
}

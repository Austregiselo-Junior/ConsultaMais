using ConsultaMaisAPI.DTOs.BaseDTOs;
using ConsultaMaisAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ConsultaMaisAPI.DTOs.Request
{
    public class LoginRequestDTO : CpfRequestBaseDTO
    {
        [Required, StringLength(64), ValidarSqlInjection]
        public string Senha { get; set; } = string.Empty;
    }
}

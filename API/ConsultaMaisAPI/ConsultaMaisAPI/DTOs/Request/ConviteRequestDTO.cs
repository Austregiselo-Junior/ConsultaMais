using ConsultaMaisAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ConsultaMaisAPI.DTOs.Request
{
    /// <summary>E-mail da pessoa convidada (rota POST /Usuario/convite, só em Development).</summary>
    public class ConviteRequestDTO
    {
        [Required, EmailAddress, StringLength(100), ValidarSqlInjection]
        public string Email { get; set; } = string.Empty;
    }
}

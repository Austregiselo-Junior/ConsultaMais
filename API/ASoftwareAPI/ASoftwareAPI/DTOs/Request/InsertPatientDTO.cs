using ASoftwareVersaoFisioterapiaAPI.DTOs.BaseDTOs;
using ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    /// <summary>
    /// Cadastro de paciente. O usuário dono do paciente vem do token, não do corpo da requisição.
    /// </summary>
    public class InsertPatientDTO : CpfRequestBaseDTO
    {
        [Required, ValidarSqlInjection]
        public string Nome { get; set; } = string.Empty;

        [Required, ValidarSqlInjection]
        public string Telefone { get; set; } = string.Empty;

        [ValidarSqlInjection]
        public string? Cep { get; set; }

        [Required, RegularExpression("^(Regular|Inadimplente)$", ErrorMessage = "StatusPagamento deve ser 'Regular' ou 'Inadimplente'.")]
        public string StatusPagamento { get; set; } = string.Empty;
    }
}

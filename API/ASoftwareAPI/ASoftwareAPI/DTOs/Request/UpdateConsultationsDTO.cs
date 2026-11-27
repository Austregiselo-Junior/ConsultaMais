using ASoftwareVersaoFisioterapiaAPI.DTOs.BaseDTOs;
using ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    /// <summary>
    /// Edição da consulta junto com o paciente dela: a procedure UpdateConsultationById atualiza
    /// os dois numa única transação. O CPF não pode ser alterado, por isso não está aqui.
    /// </summary>
    public class UpdateConsultationsDTO : ConsultationBaseDTO
    {
        [Required, ValidarSqlInjection]
        public string Nome { get; set; } = string.Empty;

        [Required, ValidarSqlInjection]
        public string Telefone { get; set; } = string.Empty;

        [ValidarSqlInjection]
        public string? Cep { get; set; }

        /// <summary>Preenchido no front com o retorno de GET /Cep/{cep} (ViaCEP).</summary>
        [StringLength(150), ValidarSqlInjection]
        public string? Logradouro { get; set; }

        /// <summary>Digitado pelo usuário (o ViaCEP não informa o número). Texto para aceitar "S/N", "120A".</summary>
        [StringLength(10), ValidarSqlInjection]
        public string? Numero { get; set; }

        /// <summary>Preenchido no front com o retorno de GET /Cep/{cep} (ViaCEP).</summary>
        [StringLength(100), ValidarSqlInjection]
        public string? Bairro { get; set; }

        [Required, RegularExpression("^(Adimplente|Inadimplente)$", ErrorMessage = "StatusPagamento deve ser 'Adimplente' ou 'Inadimplente'.")]
        public string StatusPagamento { get; set; } = string.Empty;
    }
}

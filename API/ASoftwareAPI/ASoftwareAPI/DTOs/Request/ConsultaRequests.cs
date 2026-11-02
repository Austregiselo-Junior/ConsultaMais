using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    public class ConsultaUpdateRequest
    {
        [Required]
        public DateTime DataConsulta { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "A duração deve ser positiva")]
        public int DuracaoMinutos { get; set; } = 60;

        [Required, RegularExpression("^(ComDesconto|SemDesconto)$", ErrorMessage = "Categoria deve ser ComDesconto ou SemDesconto")]
        public string Categoria { get; set; } = string.Empty;

        [Required, RegularExpression("^(Pago|Pendente)$", ErrorMessage = "Status deve ser Pago ou Pendente")]
        public string StatusPagamento { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "99999999", ErrorMessage = "O valor deve ser positivo")]
        public decimal ValorConsulta { get; set; }

        [Range(typeof(decimal), "0", "99999999", ErrorMessage = "O valor deve ser positivo")]
        public decimal ValorPago { get; set; }

        [Required]
        public DateTime Vencimento { get; set; }
    }

    // O usuário dono da consulta vem do token JWT, não do corpo da requisição
    public class ConsultaCreateRequest : ConsultaUpdateRequest
    {
        [Required]
        public int FkIdPaciente { get; set; }
    }
}

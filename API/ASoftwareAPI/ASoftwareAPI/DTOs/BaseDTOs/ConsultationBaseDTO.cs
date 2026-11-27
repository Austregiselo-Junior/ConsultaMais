using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.BaseDTOs
{
    /// <summary>
    /// Dados de uma consulta, comuns ao request de criação/atualização
    /// e ao response de detalhes da consulta.
    /// O valor final não fica aqui: ele é calculado pelo banco e só aparece no response.
    /// </summary>
    public abstract class ConsultationBaseDTO
    {
        public bool Categoria { get; set; }
        public decimal ValorConsulta { get; set; }
        /// <summary>Desconto em porcentagem (0 a 100), aplicado quando Categoria = true.</summary>
        [Range(0, 100, ErrorMessage = "O desconto deve ser uma porcentagem entre 0 e 100.")]
        public decimal ValorDesconto { get; set; }

        /// <summary>Quanto a consulta custa para o profissional (despesa). Obrigatório.</summary>
        [Required(ErrorMessage = "O custo por consulta é obrigatório."),
         Range(0, 99999999.99, ErrorMessage = "O custo por consulta não pode ser negativo.")]
        public decimal? CustoConsulta { get; set; }
        public byte DiaVencimento { get; set; }
        public DateTime DataConsulta { get; set; }
        public int DuracaoMinutos { get; set; }
    }
}

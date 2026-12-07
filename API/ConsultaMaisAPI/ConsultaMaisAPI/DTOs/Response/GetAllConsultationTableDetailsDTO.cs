using ConsultaMaisAPI.DTOs.BaseDTOs;

namespace ConsultaMaisAPI.DTOs.Response
{
    public class GetAllConsultationTableDetailsDTO : ConsultationBaseDTO
    {
        public int IdConsulta { get; set; }
        public int IdPaciente { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Telefone { get; set; } = string.Empty;
        public string Cpf { get; set; } = string.Empty;
        public string StatusPagamento { get; set; } = string.Empty;
        public string? Cep { get; set; }
        public string? Logradouro { get; set; }
        public string? Numero { get; set; }
        public string? Bairro { get; set; }

        /// <summary>Calculado pelo banco (GetConsultationFinalValue) ao inserir/atualizar a consulta.</summary>
        public decimal? ValorFinalConsulta { get; set; }

        /// <summary>'confirmacaoPendente' ou 'confirmado'; só o paciente altera (pelo link do lembrete).</summary>
        public string ConfirmacaoConsulta { get; set; } = string.Empty;
    }
}

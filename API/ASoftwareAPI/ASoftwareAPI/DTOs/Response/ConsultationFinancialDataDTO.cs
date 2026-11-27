namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Response
{
    /// <summary>Linha devolvida pela procedure GetConsultationsByPeriod.</summary>
    public class ConsultationFinancialDataDTO
    {
        public DateTime DataConsulta { get; set; }
        /// <summary>Calculado pelo banco; nulo se ainda não foi calculado.</summary>
        public decimal? ValorFinalConsulta { get; set; }
        public decimal? CustoConsulta { get; set; }
    }
}

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Response
{
    /// <summary>Um ponto do gráfico da Análise Financeira: data da consulta x receita (valor final - custo).</summary>
    public class FinancialAnalysisResponseDTO
    {
        public DateTime Data { get; set; }
        public decimal Receita { get; set; }
    }
}

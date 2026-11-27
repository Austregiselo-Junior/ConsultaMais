using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;

namespace ASoftwareVersaoFisioterapiaAPI.Services.Interfaces
{
    /// <summary>
    /// Defines the interface for financial analysis operations.
    /// </summary>
    public interface IFinancialAnalysis
    {
        /// <summary>Calcula a receita (valor final - custo) de cada consulta, na ordem recebida.</summary>
        List<FinancialAnalysisResponseDTO> ChartData(IEnumerable<ConsultationFinancialDataDTO> consultas);
    }
}

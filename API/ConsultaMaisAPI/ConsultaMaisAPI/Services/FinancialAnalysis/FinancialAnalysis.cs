using ConsultaMaisAPI.DTOs.Response;
using ConsultaMaisAPI.Services.Interfaces;

namespace ConsultaMaisAPI.Services.FinancialAnalysis
{
    public class FinancialAnalysis : IFinancialAnalysis
    {
        public List<FinancialAnalysisResponseDTO> ChartData(IEnumerable<ConsultationFinancialDataDTO> consultas)
        {
            return consultas
                .Select(c => new FinancialAnalysisResponseDTO
                {
                    Data = c.DataConsulta,
                    Receita = (c.ValorFinalConsulta ?? 0) - (c.CustoConsulta ?? 0)
                })
                .ToList();
        }
    }
}

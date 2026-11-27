namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    /// <summary>
    /// Período da Análise Financeira. Nulo = sem limite naquele lado (os dois nulos = todas as consultas).
    /// Só a data é considerada; a data final inclui o dia inteiro.
    /// </summary>
    public class FinancialAnalysisDTO
    {
        public DateOnly? Inicio { get; set; }
        public DateOnly? Fim { get; set; }
    }
}

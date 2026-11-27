namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Response
{
    public class GetFinancialAnalysisDTO
    {
        public DateTime Timer { get; set; }
        public float TotalIncome { get; set; }

        public GetFinancialAnalysisDTO(DateTime datetimer, float totalincome)
        {
            Timer = datetimer;
            TotalIncome = totalincome;
        }
    }
}

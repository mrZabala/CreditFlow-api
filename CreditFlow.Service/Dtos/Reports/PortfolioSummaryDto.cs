namespace CreditFlow.BussinesLogic.Dtos.Reports
{
    public class PortfolioSummaryDto
    {
        public decimal TotalCapitalPlaced { get; set; }
        public decimal CurrentOutstandingBalance { get; set; }
        public decimal TotalOverdue { get; set; }
        public decimal TotalCollected { get; set; }
        public int ActiveLoans { get; set; }
        public int PaidLoans { get; set; }
        public int OverdueLoans { get; set; }
    }

    public class AgingBucketDto
    {
        public string Bucket { get; set; }
        public decimal Balance { get; set; }
        public int LoanCount { get; set; }
    }

    public class CollectorPerformanceDto
    {
        public string Collector { get; set; }
        public int Actions { get; set; }
        public int PromisesToPay { get; set; }
        public int FulfilledPromises { get; set; }
        public decimal FulfillmentPercentage { get; set; }
    }
}

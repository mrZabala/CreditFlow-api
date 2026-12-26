namespace CreditFlow.Domain.Entities
{
    public class Bank : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? ContactName { get; set; }
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
        public string DefaultCurrency { get; set; } = "DOP";
        public int LegalContactStartHour { get; set; } = 8;
        public int LegalContactEndHour { get; set; } = 20;
        public int MaxDailyContactsPerClient { get; set; } = 3;
        public string? Notes { get; set; }
        public ICollection<PortfolioBatch> PortfolioBatches { get; set; } = new List<PortfolioBatch>();
        public ICollection<PortfolioAccount> PortfolioAccounts { get; set; } = new List<PortfolioAccount>();
        public ICollection<CardCatalog> CardCatalogs { get; set; } = new List<CardCatalog>();
    }
}

using CreditFlow.Common.Enums;

namespace CreditFlow.Domain.Entities
{
    public class Client : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public string DocumentNumber { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? PhotoUrl { get; set; }
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public decimal MonthlyIncome { get; set; }
        public decimal CreditLimit { get; set; }
        public RiskLevel RiskLevel { get; set; }
        public string? ExternalBankClientId { get; set; }
        public bool HasPreapprovedCard { get; set; }
        public int? PreapprovedCardCatalogId { get; set; }
        public CardCatalog? PreapprovedCardCatalog { get; set; }
        public string? PreapprovedCardName { get; set; }
        public decimal? PreapprovedLimit { get; set; }
        public ICollection<ClientPhone> Phones { get; set; } = new List<ClientPhone>();
        public ICollection<PortfolioAccount> PortfolioAccounts { get; set; } = new List<PortfolioAccount>();
        public ICollection<CardLead> CardLeads { get; set; } = new List<CardLead>();
    }
}

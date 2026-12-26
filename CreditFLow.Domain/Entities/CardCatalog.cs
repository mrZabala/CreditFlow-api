namespace CreditFlow.Domain.Entities
{
    public class CardCatalog : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int BankId { get; set; }
        public Bank Bank { get; set; } = null!;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Network { get; set; } = "Visa";
        public string Currency { get; set; } = "DOP";
        public decimal MinLimit { get; set; }
        public decimal MaxLimit { get; set; }
        public decimal AnnualFee { get; set; }
        public decimal InterestRate { get; set; }
        public string? Requirements { get; set; }
        public string? Benefits { get; set; }
        public ICollection<CardLead> CardLeads { get; set; } = new List<CardLead>();
    }
}

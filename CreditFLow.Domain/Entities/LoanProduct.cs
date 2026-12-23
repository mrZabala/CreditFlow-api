namespace CreditFlow.Domain.Entities
{
    public class LoanProduct : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public string Name { get; set; } = string.Empty;
        public decimal DefaultInterestRate { get; set; }
        public decimal LateFeeRate { get; set; }
        public int MinTermMonths { get; set; }
        public int MaxTermMonths { get; set; }
    }
}

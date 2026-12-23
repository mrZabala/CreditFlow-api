namespace CreditFlow.Domain.Entities
{
    public class PortfolioMappingTemplate : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public string Name { get; set; } = string.Empty;
        public string SourceEntity { get; set; } = string.Empty;
        public string Currency { get; set; } = "DOP";
        public string ColumnMappingJson { get; set; } = "{}";
    }
}

using CreditFlow.Common.Enums;

namespace CreditFlow.Domain.Entities
{
    public class Client : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public string DocumentNumber { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public decimal MonthlyIncome { get; set; }
        public decimal CreditLimit { get; set; }
        public RiskLevel RiskLevel { get; set; }
    }
}

using System;

namespace CreditFlow.Domain.Entities
{
    public class CommissionSettlement : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public DateTime PeriodFrom { get; set; }
        public DateTime PeriodTo { get; set; }
        public string Currency { get; set; } = "DOP";
        public int AgentCount { get; set; }
        public decimal TotalRecovery { get; set; }
        public decimal TotalCommission { get; set; }
        public decimal TotalCardBonus { get; set; }
        public decimal TotalPayout { get; set; }
        public int ClosedByUserId { get; set; }
        public DateTime ClosedAt { get; set; } = DateTime.UtcNow;
        public string SnapshotJson { get; set; } = "[]";
        public string? Notes { get; set; }
    }
}

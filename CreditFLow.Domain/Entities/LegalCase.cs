using System;

namespace CreditFlow.Domain.Entities
{
    public class LegalCase : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int PortfolioAccountId { get; set; }
        public PortfolioAccount PortfolioAccount { get; set; } = null!;
        public int ClientId { get; set; }
        public Client Client { get; set; } = null!;
        public string CaseNumber { get; set; } = string.Empty;
        public string AssignedLawyer { get; set; } = string.Empty;
        public string? CourtName { get; set; }
        public string Stage { get; set; } = "Notice"; // Notice, Demand, Litigation, Seizure, Settlement, Closed
        public decimal ClaimedAmount { get; set; }
        public decimal LegalFees { get; set; }
        public DateTime OpenedAt { get; set; } = DateTime.UtcNow;
        public DateTime? NextHearingAt { get; set; }
        public string? Notes { get; set; }
    }
}

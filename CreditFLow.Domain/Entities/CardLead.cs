using CreditFlow.Common.Enums;
using CreditFlow.Domain.Entities.Auth;

namespace CreditFlow.Domain.Entities
{
    public class CardLead : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int ClientId { get; set; }
        public Client Client { get; set; } = null!;
        public int? BankId { get; set; }
        public Bank? Bank { get; set; }
        public int? CardCatalogId { get; set; }
        public CardCatalog? CardCatalog { get; set; }
        public int? PortfolioBatchId { get; set; }
        public PortfolioBatch? PortfolioBatch { get; set; }
        public int? AssignedAgentId { get; set; }
        public User? AssignedAgent { get; set; }
        public DateTime? AssignedAt { get; set; }
        public CardLeadStage Stage { get; set; } = CardLeadStage.Lead;
        public decimal? PreapprovedLimit { get; set; }
        public decimal? ApprovedLimit { get; set; }
        public string Source { get; set; } = "BankFile";
        public DateTime? NextCallbackAt { get; set; }
        public DateTime? LastInteractionAt { get; set; }
        public DateTime? ClosedAt { get; set; }
        public string? RejectionReason { get; set; }
        public string? Notes { get; set; }
        public bool IsValidatedBySupervisor { get; set; }
        public int? ValidatedByUserId { get; set; }
        public User? ValidatedByUser { get; set; }
        public DateTime? ValidatedAt { get; set; }
    }
}

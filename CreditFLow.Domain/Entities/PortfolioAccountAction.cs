using CreditFlow.Common.Enums;
using CreditFlow.Domain.Entities.Auth;

namespace CreditFlow.Domain.Entities
{
    public class PortfolioAccountAction : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int PortfolioAccountId { get; set; }
        public PortfolioAccount PortfolioAccount { get; set; } = null!;
        public DateTime ActionDate { get; set; }
        public CollectionChannel Channel { get; set; }
        public CollectionOutcome Outcome { get; set; }
        public PortfolioAccountStatus ResultingStatus { get; set; }
        public string? PhoneUsed { get; set; }
        public PhoneStatus? PhoneStatusAtAction { get; set; }
        public int? CallDurationSeconds { get; set; }
        public string? RecordingUrl { get; set; }
        public string? ExternalCallId { get; set; }
        public string Notes { get; set; } = string.Empty;
        public DateTime? PromiseDate { get; set; }
        public decimal? PromisedAmount { get; set; }
        public DateTime? CallbackScheduledAt { get; set; }
        public int? DispositionCategoryId { get; set; }
        public DispositionCategory? DispositionCategory { get; set; }
        public int? DispositionId { get; set; }
        public Disposition? Disposition { get; set; }
        public int? CardLeadId { get; set; }
        public CardLead? CardLead { get; set; }
        public int CreatedByUserId { get; set; }
        public User CreatedByUser { get; set; } = null!;
    }
}

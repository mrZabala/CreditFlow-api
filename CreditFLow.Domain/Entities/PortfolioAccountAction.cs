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
        public string Notes { get; set; } = string.Empty;
        public DateTime? PromiseDate { get; set; }
        public decimal? PromisedAmount { get; set; }
        public int CreatedByUserId { get; set; }
        public User CreatedByUser { get; set; } = null!;
    }
}

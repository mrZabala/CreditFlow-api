using CreditFlow.Common.Enums;

namespace CreditFlow.Domain.Entities
{
    public class DispositionCategory : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public DispositionScope Scope { get; set; } = DispositionScope.Collection;
        public int SortOrder { get; set; }
        public ICollection<Disposition> Dispositions { get; set; } = new List<Disposition>();
    }

    public class Disposition : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int CategoryId { get; set; }
        public DispositionCategory Category { get; set; } = null!;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsEffectiveContact { get; set; }
        public bool RequiresCallbackDate { get; set; }
        public bool RequiresPromiseAmountAndDate { get; set; }
        public PortfolioAccountStatus? SuggestedAccountStatus { get; set; }
        public CardLeadStage? SuggestedLeadStage { get; set; }
        public int SortOrder { get; set; }
    }
}

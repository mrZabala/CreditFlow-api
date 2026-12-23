using System;
using CreditFlow.Common.Enums;

namespace CreditFlow.Domain.Entities
{
    public class CollectionAction : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int LoanId { get; set; }
        public Loan Loan { get; set; } = null!;
        public DateTime ActionDate { get; set; }
        public CollectionChannel Channel { get; set; }
        public CollectionOutcome Outcome { get; set; }
        public string Notes { get; set; } = string.Empty;
        public DateTime? PromiseDate { get; set; }
        public decimal? PromisedAmount { get; set; }
    }
}

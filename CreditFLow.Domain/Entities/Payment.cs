using System;
using System.Collections.Generic;
using CreditFlow.Common.Enums;

namespace CreditFlow.Domain.Entities
{
    public class Payment : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public string ReceiptNumber { get; set; } = string.Empty;
        public int LoanId { get; set; }
        public Loan Loan { get; set; } = null!;
        public DateTime PaymentDate { get; set; }
        public decimal TotalPaid { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public string ReferenceNumber { get; set; } = string.Empty;
        public string? IdempotencyKey { get; set; }
        public bool IsReversed { get; set; }
        public DateTime? ReversedDate { get; set; }
        public string? ReversalReason { get; set; }
        public List<PaymentAllocation> Allocations { get; set; } = new();
    }
}

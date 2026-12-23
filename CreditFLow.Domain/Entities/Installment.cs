using System;
using CreditFlow.Common.Enums;

namespace CreditFlow.Domain.Entities
{
    public class Installment : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int LoanId { get; set; }
        public Loan Loan { get; set; } = null!;
        public int InstallmentNumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal PrincipalAmount { get; set; }
        public decimal InterestAmount { get; set; }
        public decimal LateFeeAmount { get; set; }
        public decimal TotalDue { get; set; }
        public decimal AmountPaid { get; set; }
        public DateTime? PaidDate { get; set; }
        public InstallmentStatus Status { get; set; }
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}

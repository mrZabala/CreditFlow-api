using System;
using System.Collections.Generic;
using CreditFlow.Common.Enums;
using CreditFlow.Domain.Entities.Auth;

namespace CreditFlow.Domain.Entities
{
    public class Loan : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public string LoanNumber { get; set; } = string.Empty;
        public int ClientId { get; set; }
        public Client Client { get; set; } = null!;
        public int LoanProductId { get; set; }
        public LoanProduct LoanProduct { get; set; } = null!;
        public decimal PrincipalAmount { get; set; }
        public decimal InterestRate { get; set; }
        public decimal LateFeeRate { get; set; }
        public int TermMonths { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal RemainingBalance { get; set; }
        public DateTime DisbursementDate { get; set; }
        public DateTime FirstPaymentDate { get; set; }
        public LoanStatus Status { get; set; }
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
        public int? ParentLoanId { get; set; }
        public Loan? ParentLoan { get; set; }
        public int? AssignedCollectorId { get; set; }
        public User? AssignedCollector { get; set; }
        public List<Installment> Installments { get; set; } = new();
    }
}

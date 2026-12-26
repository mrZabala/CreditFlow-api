using CreditFlow.Common.Enums;
using CreditFlow.Domain.Entities.Auth;

namespace CreditFlow.Domain.Entities
{
    public class PortfolioPaymentPlan : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int PortfolioAccountId { get; set; }
        public PortfolioAccount PortfolioAccount { get; set; } = null!;
        public decimal AgreedTotalAmount { get; set; }
        public decimal DownPaymentAmount { get; set; }
        public int InstallmentsCount { get; set; }
        public PaymentPlanFrequency Frequency { get; set; } = PaymentPlanFrequency.Monthly;
        public DateTime FirstDueDate { get; set; }
        public PaymentPlanStatus Status { get; set; } = PaymentPlanStatus.Active;
        public decimal DiscountAmount { get; set; }
        public decimal DiscountPercentage { get; set; }
        public string? ApprovedBy { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string? RejectionReason { get; set; }
        public string? Notes { get; set; }
        public int CreatedByUserId { get; set; }
        public User CreatedByUser { get; set; } = null!;
        public ICollection<PortfolioPaymentPlanInstallment> Installments { get; set; } = new List<PortfolioPaymentPlanInstallment>();
    }

    public class PortfolioPaymentPlanInstallment : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int PaymentPlanId { get; set; }
        public PortfolioPaymentPlan PaymentPlan { get; set; } = null!;
        public int InstallmentNumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal ScheduledAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public DateTime? PaidDate { get; set; }
        public InstallmentStatus Status { get; set; } = InstallmentStatus.Pending;
    }

    public class PortfolioAccountPayment : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int PortfolioAccountId { get; set; }
        public PortfolioAccount PortfolioAccount { get; set; } = null!;
        public int? PaymentPlanId { get; set; }
        public PortfolioPaymentPlan? PaymentPlan { get; set; }
        public string ReceiptNumber { get; set; } = string.Empty;
        public DateTime PaymentDate { get; set; }
        public decimal Amount { get; set; }
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
        public string? ReferenceNumber { get; set; }
        public string? IdempotencyKey { get; set; }
        public string? EvidenceFileName { get; set; }
        public string? EvidenceContentType { get; set; }
        public string? EvidenceDataBase64 { get; set; }
        public string? Notes { get; set; }
        public PaymentReconciliationStatus ReconciliationStatus { get; set; } = PaymentReconciliationStatus.Reported;
        public int? ApprovedByUserId { get; set; }
        public User? ApprovedByUser { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string? RejectionReason { get; set; }
        public int? ReconciledBatchId { get; set; }
        public PortfolioBatch? ReconciledBatch { get; set; }
        public bool IsReversed { get; set; }
        public string? ReversalReason { get; set; }
        public DateTime? ReversedAt { get; set; }
        public int CreatedByUserId { get; set; }
        public User CreatedByUser { get; set; } = null!;
    }

    public class PortfolioAuditLog : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int? PortfolioAccountId { get; set; }
        public PortfolioAccount? PortfolioAccount { get; set; }
        public string EntityType { get; set; } = "PortfolioAccount";
        public int? EntityId { get; set; }
        public string ActionType { get; set; } = string.Empty;
        public string? PreviousValue { get; set; }
        public string? NewValue { get; set; }
        public string Reason { get; set; } = string.Empty;
        public int? PerformedByUserId { get; set; }
        public User? PerformedByUser { get; set; }
        public string PerformedBy { get; set; } = string.Empty;
        public DateTime PerformedAt { get; set; } = DateTime.UtcNow;
    }
}

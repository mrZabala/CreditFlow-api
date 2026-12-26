using CreditFlow.Common.Enums;
using CreditFlow.Domain.Entities.Auth;

namespace CreditFlow.Domain.Entities
{
    public class PortfolioAccount : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int PortfolioBatchId { get; set; }
        public PortfolioBatch PortfolioBatch { get; set; } = null!;
        public int? BankId { get; set; }
        public Bank? Bank { get; set; }
        public string ExternalAccountNumber { get; set; } = string.Empty;
        public string DocumentNumber { get; set; } = string.Empty;
        public string DebtorName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string? SecondaryPhone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? ProductName { get; set; }
        public decimal PrincipalBalance { get; set; }
        public decimal InterestBalance { get; set; }
        public decimal LateFeeBalance { get; set; }
        public decimal TotalDebt { get; set; }
        public decimal PaidAmount { get; set; }
        public int DaysPastDue { get; set; }
        public PortfolioAccountStatus Status { get; set; } = PortfolioAccountStatus.Pending;
        public CaseLifecycleStatus LifecycleStatus { get; set; } = CaseLifecycleStatus.New;
        public DateTime? ReturnedAt { get; set; }
        public string? ReturnedReason { get; set; }
        public string? RefusalReason { get; set; }
        public DateTime? EscalatedAt { get; set; }
        public DateTime? ReopenedAt { get; set; }
        public string? ReopenedBy { get; set; }
        public string? ReopenReason { get; set; }
        public int? AssignedCollectorId { get; set; }
        public User? AssignedCollector { get; set; }
        public DateTime? AssignedAt { get; set; }
        public DateTime? LastActionDate { get; set; }
        public DateTime? NextCallbackDate { get; set; }
        public DateTime? NextPromiseDate { get; set; }
        public decimal? NextPromiseAmount { get; set; }
        public int? LastDispositionId { get; set; }
        public Disposition? LastDisposition { get; set; }
        public string? Notes { get; set; }
        public string? ExtraDataJson { get; set; }
        public int? ClientId { get; set; }
        public Client? Client { get; set; }
        public ICollection<PortfolioAccountAction> Actions { get; set; } = new List<PortfolioAccountAction>();
        public ICollection<PortfolioPaymentPlan> PaymentPlans { get; set; } = new List<PortfolioPaymentPlan>();
        public ICollection<PortfolioAccountPayment> Payments { get; set; } = new List<PortfolioAccountPayment>();
    }
}

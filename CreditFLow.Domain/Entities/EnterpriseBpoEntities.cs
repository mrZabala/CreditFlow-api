using CreditFlow.Domain.Entities.Auth;

namespace CreditFlow.Domain.Entities
{
    public class QaEvaluation : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int PortfolioAccountActionId { get; set; }
        public PortfolioAccountAction PortfolioAccountAction { get; set; } = null!;
        public int AgentUserId { get; set; }
        public User AgentUser { get; set; } = null!;
        public int EvaluatorUserId { get; set; }
        public User EvaluatorUser { get; set; } = null!;
        public int GreetingScore { get; set; }
        public int VerificationScore { get; set; }
        public int ObjectionHandlingScore { get; set; }
        public int DispositionAccuracyScore { get; set; }
        public decimal TotalScore { get; set; }
        public bool Passed { get; set; }
        public string? Feedback { get; set; }
        public DateTime EvaluatedAt { get; set; } = DateTime.UtcNow;
    }

    public class CommissionRule : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public string Name { get; set; } = string.Empty;
        public int MinDaysPastDue { get; set; }
        public int MaxDaysPastDue { get; set; }
        public decimal RecoveryCommissionPercentage { get; set; }
        public decimal CardActivationBonus { get; set; }
        public string Currency { get; set; } = "DOP";
    }

    public class DebtorPortalToken : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public string Token { get; set; } = string.Empty;
        public int PortfolioAccountId { get; set; }
        public PortfolioAccount PortfolioAccount { get; set; } = null!;
        public int? ClientId { get; set; }
        public Client? Client { get; set; }
        public DateTime ExpiresAt { get; set; }
        public bool IsUsed { get; set; }
        public DateTime? UsedAt { get; set; }
        public int CreatedByUserId { get; set; }
        public User CreatedByUser { get; set; } = null!;
    }
}

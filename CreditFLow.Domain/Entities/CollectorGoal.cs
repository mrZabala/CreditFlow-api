using CreditFlow.Common.Enums;
using CreditFlow.Domain.Entities.Auth;

namespace CreditFlow.Domain.Entities
{
    public class CollectorGoal : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int UserId { get; set; }
        public User User { get; set; } = null!;
        public int? TeamId { get; set; }
        public CollectorTeam? Team { get; set; }
        public GoalPeriodType PeriodType { get; set; } = GoalPeriodType.Monthly;
        public decimal CollectionGoalAmount { get; set; }
        public int TargetClientsCount { get; set; }
        public int TargetCardsActivated { get; set; }
        public DateTime GoalDueDate { get; set; }
        public string Currency { get; set; } = "DOP";
        public bool IsCurrent { get; set; }
    }
}

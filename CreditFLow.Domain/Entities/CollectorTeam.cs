using CreditFlow.Domain.Entities.Auth;

namespace CreditFlow.Domain.Entities
{
    public class CollectorTeam : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int? SupervisorUserId { get; set; }
        public User? SupervisorUser { get; set; }
        public string Currency { get; set; } = "DOP";
        public decimal TeamGoalAmount { get; set; }
        public DateTime? GoalDueDate { get; set; }
        public bool Active { get; set; } = true;
        public ICollection<User> Members { get; set; } = new List<User>();
        public ICollection<CollectorGoal> Goals { get; set; } = new List<CollectorGoal>();
    }
}

using CreditFlow.Common.Enums;
using CreditFlow.Domain.Entities;

namespace CreditFlow.Domain.Entities.Auth
{
    public class User : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public int RoleId { get; set; }
        public Role Role { get; set; } = null!;
        public int? TeamId { get; set; }
        public CollectorTeam? Team { get; set; }
        public AgentSpecialty AgentSpecialty { get; set; } = AgentSpecialty.Collection;
        public AgentLiveStatus LiveStatus { get; set; } = AgentLiveStatus.Offline;
        public DateTime? LiveStatusUpdatedAt { get; set; }
        public DateTime? LastLoginDate { get; set; }
    }
}

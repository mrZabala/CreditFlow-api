using CreditFlow.Common.Enums;

namespace CreditFlow.Domain.Entities
{
    public class ClientPhone : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int ClientId { get; set; }
        public Client Client { get; set; } = null!;
        public string PhoneNumber { get; set; } = string.Empty;
        public PhoneType Type { get; set; } = PhoneType.Mobile;
        public PhoneStatus Status { get; set; } = PhoneStatus.ActiveValidated;
        public string? Relationship { get; set; }
        public bool IsPrimary { get; set; }
        public bool IsWhatsAppEnabled { get; set; }
        public bool IsVerified { get; set; }
        public int AttemptCount { get; set; }
        public int SuccessfulContacts { get; set; }
        public DateTime? LastAttemptAt { get; set; }
        public string? Notes { get; set; }
    }
}

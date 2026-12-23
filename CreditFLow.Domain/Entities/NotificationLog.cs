using CreditFlow.Common.Enums;

namespace CreditFlow.Domain.Entities
{
    public class NotificationLog : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public int ClientId { get; set; }
        public int? LoanId { get; set; }
        public CollectionChannel Channel { get; set; }
        public string Recipient { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        public DateTime? SentAt { get; set; }
        public string? ErrorMessage { get; set; }
        public Client Client { get; set; } = null!;
        public Loan? Loan { get; set; }
    }
}

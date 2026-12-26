using CreditFlow.Common.Enums;

namespace CreditFlow.Domain.Entities
{
    public class ContactTemplate : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public ContactTemplateChannel Channel { get; set; } = ContactTemplateChannel.WhatsApp;
        public DispositionScope Scope { get; set; } = DispositionScope.Collection;
        public string? Subject { get; set; }
        public string Body { get; set; } = string.Empty;
    }
}

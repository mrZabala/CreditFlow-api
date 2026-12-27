namespace CreditFlow.Domain.Entities
{
    public class ReassignmentRule : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;
        public string Name { get; set; } = string.Empty;
        public int StaleDaysThreshold { get; set; } = 7;
        public int BrokenPromisesThreshold { get; set; } = 2;
        public string ActionType { get; set; } = "ReassignCollector"; // ReassignCollector, EscalateSupervisor, EscalateLegal
        public bool IsEnabled { get; set; } = true;
        public string? Notes { get; set; }
    }
}

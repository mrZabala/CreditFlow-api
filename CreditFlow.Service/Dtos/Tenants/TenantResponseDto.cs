namespace CreditFlow.BussinesLogic.Dtos.Tenants
{
    public class TenantResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string TaxId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string SubscriptionPlan { get; set; } = string.Empty;
        public int MaxUsers { get; set; }
        public bool IsActive { get; set; }
    }
}

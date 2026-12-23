namespace CreditFlow.BussinesLogic.Dtos.Tenants
{
    public class TenantResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string CompanyName => Name;
        public string TaxId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string CompanyEmail => Email;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string SubscriptionPlan { get; set; } = string.Empty;
        public int MaxUsers { get; set; }
        public int CurrentUsersCount { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreationDate { get; set; }
    }

    public class UpdateTenantLimitsDto
    {
        public string SubscriptionPlan { get; set; } = string.Empty;
        public int MaxUsers { get; set; }
    }
}

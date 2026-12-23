namespace CreditFlow.BussinesLogic.Dtos.Tenants
{
    public class OnboardTenantDto
    {
        public string CompanyName { get; set; } = string.Empty;
        public string TaxId { get; set; } = string.Empty;
        public string CompanyEmail { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string SubscriptionPlan { get; set; } = "Basic";
        public int MaxUsers { get; set; } = 10;
        public string TimeZone { get; set; } = "America/Santo_Domingo";
        public string AdminFullName { get; set; } = string.Empty;
        public string AdminUsername { get; set; } = string.Empty;
        public string AdminEmail { get; set; } = string.Empty;
        public string AdminPassword { get; set; } = string.Empty;
    }
}

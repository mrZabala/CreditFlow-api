namespace CreditFlow.BussinesLogic.Dtos.Auth
{
    public class UpdateTenantUserDto
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? RoleName { get; set; }
    }
}

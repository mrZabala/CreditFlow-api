namespace CreditFlow.BussinesLogic.Dtos.Auth
{
    public class UpdateTenantUserDto
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int? RoleId { get; set; }
        public string? RoleName { get; set; }
        public bool? Active { get; set; }
        public string? NewPassword { get; set; }
    }
}

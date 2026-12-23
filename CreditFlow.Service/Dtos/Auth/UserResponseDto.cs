namespace CreditFlow.BussinesLogic.Dtos.Auth
{
    public class UserResponseDto
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public string FullName { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public System.DateTime? LastLoginDate { get; set; }
    }
}

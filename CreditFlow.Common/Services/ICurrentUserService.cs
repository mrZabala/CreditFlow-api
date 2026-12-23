namespace CreditFlow.Common.Services
{
    public interface ICurrentUserService
    {
        int? UserId { get; }
        int? TenantId { get; }
        string Username { get; }
        string Role { get; }
        bool IsAuthenticated { get; }
    }
}

using CreditFlow.Common.Services;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private ClaimsPrincipal User => _httpContextAccessor.HttpContext?.User ?? new ClaimsPrincipal();
        public int? UserId
        {
            get
            {
                var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("UserId");
                return int.TryParse(value, out var id) ? id : null;
            }
        }
        public int? TenantId
        {
            get
            {
                var value = User.FindFirstValue("tenant_id");
                return int.TryParse(value, out var tenantId) && tenantId > 0 ? tenantId : null;
            }
        }
        public string Username => User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
        public string Role => User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        public bool IsAuthenticated => User.Identity?.IsAuthenticated == true;
    }
}

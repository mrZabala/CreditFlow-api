using CreditFlow.BussinesLogic.Dtos.Tenants;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/tenants")]
    public class TenantsController : ControllerBase
    {
        private readonly ITenantService _tenantService;

        public TenantsController(ITenantService tenantService) => _tenantService = tenantService;

        [HttpPost("onboard")]
        [AllowAnonymous]
        [EnableRateLimiting("PublicPolicy")]
        public Task<TenantResponseDto> Onboard(OnboardTenantDto request, CancellationToken cancellationToken)
        {
            // En auto-registro público restringir plan y límite de usuarios para evitar abuso
            request.SubscriptionPlan = "Basic";
            request.MaxUsers = Math.Clamp(request.MaxUsers <= 0 ? 5 : request.MaxUsers, 1, 5);
            return _tenantService.OnboardAsync(request, cancellationToken);
        }

        [HttpPost]
        [Authorize(Policy = SecurityPolicies.SuperAdminOnly)]
        public Task<TenantResponseDto> Create(OnboardTenantDto request, CancellationToken cancellationToken)
            => _tenantService.OnboardAsync(request, cancellationToken);

        [HttpGet]
        [Authorize(Policy = SecurityPolicies.SuperAdminOnly)]
        public Task<IReadOnlyList<TenantResponseDto>> GetAll(CancellationToken cancellationToken)
            => _tenantService.GetAllAsync(cancellationToken);

        [HttpPatch("{id:int}/status")]
        [Authorize(Policy = SecurityPolicies.SuperAdminOnly)]
        public Task<TenantResponseDto> SetStatus(int id, UpdateTenantStatusDto request, CancellationToken cancellationToken)
            => _tenantService.SetStatusAsync(id, request.IsActive, cancellationToken);

        [HttpPut("{id:int}")]
        [HttpPatch("{id:int}/limits")]
        [Authorize(Policy = SecurityPolicies.SuperAdminOnly)]
        public Task<TenantResponseDto> UpdateLimits(int id, UpdateTenantLimitsDto request, CancellationToken cancellationToken)
            => _tenantService.UpdateLimitsAsync(id, request, cancellationToken);
    }
}

using CreditFlow.BussinesLogic.Dtos.Tenants;

namespace CreditFlow.BussinesLogic.Services.Abstract
{
    public interface ITenantService
    {
        Task<TenantResponseDto> OnboardAsync(OnboardTenantDto request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<TenantResponseDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<TenantResponseDto> SetStatusAsync(int id, bool isActive, CancellationToken cancellationToken = default);
        Task<TenantResponseDto> UpdateLimitsAsync(int id, UpdateTenantLimitsDto request, CancellationToken cancellationToken = default);
    }
}

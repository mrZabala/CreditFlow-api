using CreditFlow.BussinesLogic.Dtos.Auth;

namespace CreditFlow.BussinesLogic.Services.Abstract
{
    public interface ITenantUserService
    {
        Task<IReadOnlyList<UserResponseDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<UserResponseDto> CreateAsync(CreateTenantUserDto request, CancellationToken cancellationToken = default);
        Task<UserResponseDto> UpdateAsync(int id, UpdateTenantUserDto request, CancellationToken cancellationToken = default);
        Task<UserResponseDto> SetActiveAsync(int id, bool active, CancellationToken cancellationToken = default);
    }
}

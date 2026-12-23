using CreditFlow.BussinesLogic.Dtos.Users;
using CreditFlow.BussinesLogic.Dtos.Teams;
using CreditFlow.Common.Models;

namespace CreditFlow.BussinesLogic.Services.Abstract
{
    public interface IUserManagementService
    {
        Task<PagedResponseDto<ManagedUserDto>> GetPagedAsync(int pageNumber, int pageSize, string? search, string? role, bool includeArchived, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<CollectorOptionDto>> GetCollectorsAsync(CancellationToken cancellationToken = default);
        Task<ManagedUserDto> GetAsync(int id, CancellationToken cancellationToken = default);
        Task<ManagedUserDto> CreateAsync(CreateUserRequestDto request, CancellationToken cancellationToken = default);
        Task<ManagedUserDto> UpdateAsync(int id, UpdateUserRequestDto request, CancellationToken cancellationToken = default);
        Task ArchiveAsync(int id, CancellationToken cancellationToken = default);
        Task<ManagedUserDto> RestoreAsync(int id, CancellationToken cancellationToken = default);
        Task<CreditFlow.BussinesLogic.Dtos.Teams.TeamMemberPerformanceDto> AssignGoalAsync(int id, AssignCollectorGoalRequestDto request, CancellationToken cancellationToken = default);
    }
}

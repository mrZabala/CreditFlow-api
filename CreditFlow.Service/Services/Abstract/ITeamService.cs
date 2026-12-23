using CreditFlow.BussinesLogic.Dtos.Teams;

namespace CreditFlow.BussinesLogic.Services.Abstract
{
    public interface ITeamService
    {
        Task<IReadOnlyList<CollectorTeamDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<TeamPerformanceDashboardDto> GetPerformanceAsync(CancellationToken cancellationToken = default);
        Task<CollectorTeamDto> CreateAsync(CreateTeamRequestDto request, CancellationToken cancellationToken = default);
        Task<CollectorTeamDto> UpdateAsync(int id, UpdateTeamRequestDto request, CancellationToken cancellationToken = default);
        Task ArchiveAsync(int id, CancellationToken cancellationToken = default);
    }
}

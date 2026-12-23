using CreditFlow.BussinesLogic.Dtos.Teams;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Exceptions;
using CreditFlow.Common.Services;
using CreditFlow.DataAccess;
using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class TeamService : ITeamService
    {
        private readonly CreditFlowDbContext _context; private readonly ICurrentUserService _currentUser;
        public TeamService(CreditFlowDbContext context, ICurrentUserService currentUser) { _context = context; _currentUser = currentUser; }
        public async Task<IReadOnlyList<CollectorTeamDto>> GetAllAsync(CancellationToken cancellationToken = default) => (await _context.CollectorTeams.Include(x => x.Members).Where(x => x.TenantId == Tenant()).ToListAsync(cancellationToken)).Select(Map).ToList();
        public async Task<TeamPerformanceDashboardDto> GetPerformanceAsync(CancellationToken cancellationToken = default) { var accounts = _context.PortfolioAccounts.Where(x => x.TenantId == Tenant()); return new TeamPerformanceDashboardDto { TotalAssignedAccounts = await accounts.CountAsync(x => x.AssignedCollectorId.HasValue, cancellationToken), TotalAssignedDebt = await accounts.Where(x => x.AssignedCollectorId.HasValue).SumAsync(x => (decimal?)x.TotalDebt, cancellationToken) ?? 0, Teams = await GetAllAsync(cancellationToken) }; }
        public async Task<CollectorTeamDto> CreateAsync(CreateTeamRequestDto request, CancellationToken cancellationToken = default) { var team = new CollectorTeam { TenantId = Tenant(), Name = request.Name.Trim(), Description = request.Description.Trim(), SupervisorUserId = request.SupervisorUserId, Currency = request.Currency, TeamGoalAmount = request.TeamGoalAmount, GoalDueDate = request.GoalDueDate }; _context.CollectorTeams.Add(team); await _context.SaveChangesAsync(cancellationToken); return Map(team); }
        public async Task<CollectorTeamDto> UpdateAsync(int id, UpdateTeamRequestDto request, CancellationToken cancellationToken = default) { var team = await _context.CollectorTeams.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == Tenant(), cancellationToken) ?? throw NotFound(); team.Name = request.Name.Trim(); team.Description = request.Description.Trim(); team.SupervisorUserId = request.SupervisorUserId; team.Currency = request.Currency; team.TeamGoalAmount = request.TeamGoalAmount; team.GoalDueDate = request.GoalDueDate; team.Active = request.Active; await _context.SaveChangesAsync(cancellationToken); return Map(team); }
        public async Task ArchiveAsync(int id, CancellationToken cancellationToken = default) { var team = await _context.CollectorTeams.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == Tenant(), cancellationToken) ?? throw NotFound(); team.IsDeleted = true; team.Active = false; await _context.SaveChangesAsync(cancellationToken); }
        private int Tenant() => _currentUser.TenantId ?? throw new BusinessException("TENANT_CONTEXT_REQUIRED", "El tenant activo es obligatorio.", HttpStatusCode.Forbidden); private static BusinessException NotFound() => new("TEAM_404", "Equipo no encontrado.", HttpStatusCode.NotFound); private static CollectorTeamDto Map(CollectorTeam x) => new() { Id = x.Id, Name = x.Name, Description = x.Description, SupervisorUserId = x.SupervisorUserId, Currency = x.Currency, TeamGoalAmount = x.TeamGoalAmount, GoalDueDate = x.GoalDueDate, Active = x.Active, Members = x.Members.Select(u => new TeamMemberPerformanceDto { UserId = u.Id, FullName = u.FullName, Username = u.Username }).ToList() };
    }
}

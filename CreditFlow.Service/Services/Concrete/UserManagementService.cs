using CreditFlow.BussinesLogic.Dtos.Teams;
using CreditFlow.BussinesLogic.Dtos.Users;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Exceptions;
using CreditFlow.Common.Helpers;
using CreditFlow.Common.Models;
using CreditFlow.Common.Services;
using CreditFlow.DataAccess;
using CreditFlow.Domain.Entities;
using CreditFlow.Domain.Entities.Auth;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class UserManagementService : IUserManagementService
    {
        private readonly CreditFlowDbContext _context;
        private readonly ICurrentUserService _currentUser;
        public UserManagementService(CreditFlowDbContext context, ICurrentUserService currentUser) { _context = context; _currentUser = currentUser; }

        public async Task<PagedResponseDto<ManagedUserDto>> GetPagedAsync(int pageNumber, int pageSize, string? search, string? role, bool includeArchived, CancellationToken cancellationToken = default)
        {
            pageNumber = Math.Max(1, pageNumber); pageSize = Math.Clamp(pageSize, 1, 100);
            var query = _context.Users.IgnoreQueryFilters().Include(x => x.Role).Include(x => x.Team).AsNoTracking().Where(x => x.TenantId == RequireTenant());
            if (!includeArchived) query = query.Where(x => !x.IsDeleted);
            if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.FullName.Contains(search) || x.Username.Contains(search) || x.Email.Contains(search));
            if (!string.IsNullOrWhiteSpace(role)) query = query.Where(x => x.Role.Name == role);
            var total = await query.CountAsync(cancellationToken);
            var users = await query.OrderBy(x => x.FullName).Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
            var ids = users.Select(x => x.Id).ToArray();
            var accountCounts = await _context.PortfolioAccounts.IgnoreQueryFilters().Where(x => x.TenantId == RequireTenant() && x.AssignedCollectorId.HasValue && ids.Contains(x.AssignedCollectorId.Value) && x.Status != Common.Enums.PortfolioAccountStatus.Paid).GroupBy(x => x.AssignedCollectorId!.Value).Select(x => new { Id = x.Key, Count = x.Count() }).ToDictionaryAsync(x => x.Id, x => x.Count, cancellationToken);
            return new PagedResponseDto<ManagedUserDto> { Items = users.Select(x => Map(x, accountCounts.GetValueOrDefault(x.Id))).ToList(), PageNumber = pageNumber, PageSize = pageSize, TotalCount = total };
        }

        public async Task<IReadOnlyList<CollectorOptionDto>> GetCollectorsAsync(CancellationToken cancellationToken = default)
        {
            var tenant = RequireTenant();
            return await _context.Users.Include(x => x.Role).Where(x => x.TenantId == tenant && x.Active && !x.IsDeleted && x.Role.Name == Common.Constants.AppRoles.Collector).Select(x => new CollectorOptionDto { Id = x.Id, FullName = x.FullName, Username = x.Username, Email = x.Email, ActiveAssignedAccounts = _context.PortfolioAccounts.Count(a => a.AssignedCollectorId == x.Id && a.Status != Common.Enums.PortfolioAccountStatus.Paid), ActiveAssignedBalance = _context.PortfolioAccounts.Where(a => a.AssignedCollectorId == x.Id && a.Status != Common.Enums.PortfolioAccountStatus.Paid).Sum(a => (decimal?)a.TotalDebt) ?? 0 }).ToListAsync(cancellationToken);
        }

        public async Task<ManagedUserDto> GetAsync(int id, CancellationToken cancellationToken = default) => Map(await _context.Users.IgnoreQueryFilters().Include(x => x.Role).Include(x => x.Team).FirstOrDefaultAsync(x => x.Id == id && x.TenantId == RequireTenant(), cancellationToken) ?? throw NotFound(), 0);
        public async Task<ManagedUserDto> CreateAsync(CreateUserRequestDto request, CancellationToken cancellationToken = default)
        {
            var tenant = RequireTenant();
            if (await _context.Users.IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenant && (x.Email == request.Email || x.Username == request.Username), cancellationToken)) throw new BusinessException("AUTH_003", "El email o username ya está registrado.", HttpStatusCode.Conflict);
            var role = await _context.Roles.FirstOrDefaultAsync(x => x.Id == request.RoleId, cancellationToken) ?? throw new BusinessException("AUTH_004", "El rol no existe.", HttpStatusCode.NotFound);
            var user = new User { TenantId = tenant, FullName = request.FullName.Trim(), Username = request.Username.Trim(), Email = request.Email.Trim(), PasswordHash = PasswordHasher.Hash(request.Password), RoleId = role.Id, Active = true };
            _context.Users.Add(user); await _context.SaveChangesAsync(cancellationToken); user.Role = role; return Map(user, 0);
        }
        public async Task<ManagedUserDto> UpdateAsync(int id, UpdateUserRequestDto request, CancellationToken cancellationToken = default)
        {
            var user = await _context.Users.Include(x => x.Role).Include(x => x.Team).FirstOrDefaultAsync(x => x.Id == id && x.TenantId == RequireTenant(), cancellationToken) ?? throw NotFound();
            user.FullName = request.FullName.Trim(); user.Email = request.Email.Trim(); user.Active = request.Active; user.RoleId = (await _context.Roles.FindAsync([request.RoleId], cancellationToken))?.Id ?? throw new BusinessException("AUTH_004", "El rol no existe.", HttpStatusCode.NotFound); if (!string.IsNullOrWhiteSpace(request.NewPassword)) user.PasswordHash = PasswordHasher.Hash(request.NewPassword); await _context.SaveChangesAsync(cancellationToken); return Map(user, 0);
        }
        public async Task ArchiveAsync(int id, CancellationToken cancellationToken = default)
        {
            if (id == _currentUser.UserId) throw new BusinessException("USER_001", "No puedes archivarte a ti mismo.", HttpStatusCode.BadRequest);
            var user = await _context.Users.Include(x => x.Role).FirstOrDefaultAsync(x => x.Id == id && x.TenantId == RequireTenant(), cancellationToken) ?? throw NotFound();
            EnsureCanManageTargetRole(user.Role?.Name ?? string.Empty);
            user.IsDeleted = true; user.Active = false; var tokens = await _context.RefreshTokens.Where(x => x.UserId == id && !x.IsRevoked).ToListAsync(cancellationToken); tokens.ForEach(x => x.IsRevoked = true); await _context.SaveChangesAsync(cancellationToken);
        }
        public async Task<ManagedUserDto> RestoreAsync(int id, CancellationToken cancellationToken = default)
        {
            var user = await _context.Users.IgnoreQueryFilters().Include(x => x.Role).Include(x => x.Team).FirstOrDefaultAsync(x => x.Id == id && x.TenantId == RequireTenant(), cancellationToken) ?? throw NotFound();
            EnsureCanManageTargetRole(user.Role?.Name ?? string.Empty);
            user.IsDeleted = false; user.Active = true; await _context.SaveChangesAsync(cancellationToken); return Map(user, 0);
        }
        private void EnsureCanManageTargetRole(string targetRole)
        {
            if (string.Equals(_currentUser.Role, Common.Constants.AppRoles.Supervisor, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(targetRole, Common.Constants.AppRoles.Supervisor, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(targetRole, Common.Constants.AppRoles.Collector, StringComparison.OrdinalIgnoreCase))
            {
                throw new BusinessException("AUTH_ROLE_005", "Un supervisor solo puede gestionar usuarios con rol Supervisor o Agente.", HttpStatusCode.Forbidden);
            }
        }
        public async Task<CreditFlow.BussinesLogic.Dtos.Teams.TeamMemberPerformanceDto> AssignGoalAsync(int id, AssignCollectorGoalRequestDto request, CancellationToken cancellationToken = default) { var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == RequireTenant(), cancellationToken) ?? throw NotFound(); user.TeamId = request.TeamId; var current = await _context.CollectorGoals.FirstOrDefaultAsync(x => x.UserId == id && x.IsCurrent, cancellationToken); if (current != null) current.IsCurrent = false; _context.CollectorGoals.Add(new CollectorGoal { TenantId = user.TenantId, UserId = id, TeamId = request.TeamId, CollectionGoalAmount = request.CollectionGoalAmount, TargetClientsCount = request.TargetClientsCount, GoalDueDate = request.GoalDueDate, IsCurrent = true }); await _context.SaveChangesAsync(cancellationToken); return new CreditFlow.BussinesLogic.Dtos.Teams.TeamMemberPerformanceDto { UserId = id, FullName = user.FullName, Username = user.Username, CollectionGoalAmount = request.CollectionGoalAmount, DaysRemaining = (request.GoalDueDate.Date - DateTime.UtcNow.Date).Days }; }
        private int RequireTenant() => _currentUser.TenantId ?? throw new BusinessException("TENANT_CONTEXT_REQUIRED", "El tenant activo es obligatorio.", HttpStatusCode.Forbidden);
        private static BusinessException NotFound() => new("USER_404", "Usuario no encontrado.", HttpStatusCode.NotFound);
        private static ManagedUserDto Map(User x, int count) => new() { Id = x.Id, FullName = x.FullName, Username = x.Username, Email = x.Email, RoleId = x.RoleId, Role = x.Role?.Name ?? string.Empty, Active = x.Active, IsArchived = x.IsDeleted, AssignedAccountsCount = count, TeamId = x.TeamId, TeamName = x.Team?.Name, LastLoginDate = x.LastLoginDate, CreationDate = x.CreationDate };
    }
}

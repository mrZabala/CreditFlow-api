using CreditFlow.BussinesLogic.Dtos.Auth;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Exceptions;
using CreditFlow.Common.Helpers;
using CreditFlow.Common.Services;
using CreditFlow.DataAccess;
using CreditFlow.Domain.Entities.Auth;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class TenantUserService : ITenantUserService
    {
        private static readonly string[] AllowedRoles = [AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Collector];
        private static readonly string[] SupervisorAllowedRoles = [AppRoles.Supervisor, AppRoles.Collector];
        private readonly CreditFlowDbContext _context;
        private readonly ICurrentUserService _currentUser;

        public TenantUserService(CreditFlowDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<IReadOnlyList<UserResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var query = _context.Users.AsNoTracking().Include(x => x.Role).AsQueryable();
            if (string.Equals(_currentUser.Role, AppRoles.SuperAdmin, StringComparison.Ordinal))
                query = query.IgnoreQueryFilters();
            return await query.OrderBy(x => x.FullName).Select(ToDtoExpression()).ToListAsync(cancellationToken);
        }

        public async Task<UserResponseDto> CreateAsync(CreateTenantUserDto request, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var role = await ResolveRoleAsync(request.RoleId, request.RoleName, cancellationToken);
            EnsureCanManageTargetRole(role.Name);

            var tenant = await _context.Tenants.FirstOrDefaultAsync(x => x.Id == tenantId && x.IsActive, cancellationToken);
            if (tenant == null)
                throw new BusinessException("TENANT_006", "La empresa no existe o está inactiva.", HttpStatusCode.Forbidden);
            if (await _context.Users.CountAsync(cancellationToken) >= tenant.MaxUsers)
                throw new BusinessException("TENANT_007", "La empresa alcanzó el límite máximo de usuarios.", HttpStatusCode.Conflict);
            if (await _context.Users.IgnoreQueryFilters().AnyAsync(x => x.Email == request.Email || x.Username == request.Username, cancellationToken))
                throw new BusinessException("AUTH_003", "El email o username ya está registrado.", HttpStatusCode.Conflict);

            var user = new User
            {
                TenantId = tenantId,
                FullName = request.FullName.Trim(),
                Username = request.Username.Trim(),
                Email = request.Email.Trim(),
                PasswordHash = PasswordHasher.Hash(request.Password),
                RoleId = role.Id,
                Role = role,
                Active = true
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync(cancellationToken);
            return ToDto(user);
        }

        public async Task<UserResponseDto> UpdateAsync(int id, UpdateTenantUserDto request, CancellationToken cancellationToken = default)
        {
            RequireTenant();
            var user = await _context.Users.Include(x => x.Role).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (user == null)
                throw new BusinessException("AUTH_USER_001", "No se encontró el usuario en la empresa actual.", HttpStatusCode.NotFound);

            EnsureCanManageTargetRole(user.Role?.Name ?? string.Empty);

            if (await _context.Users.IgnoreQueryFilters().AnyAsync(x => x.Id != id && x.Email == request.Email, cancellationToken))
                throw new BusinessException("AUTH_003", "El email ya está registrado.", HttpStatusCode.Conflict);

            user.FullName = request.FullName.Trim();
            user.Email = request.Email.Trim();

            if (request.Active.HasValue)
                user.Active = request.Active.Value;

            if (!string.IsNullOrWhiteSpace(request.NewPassword))
                user.PasswordHash = PasswordHasher.Hash(request.NewPassword.Trim());

            if ((request.RoleId.HasValue && request.RoleId.Value > 0) || !string.IsNullOrWhiteSpace(request.RoleName))
            {
                var role = await ResolveRoleAsync(request.RoleId, request.RoleName, cancellationToken);
                EnsureCanManageTargetRole(role.Name);
                user.Role = role;
                user.RoleId = role.Id;
            }
            await _context.SaveChangesAsync(cancellationToken);
            return ToDto(user);
        }

        public async Task<UserResponseDto> SetActiveAsync(int id, bool active, CancellationToken cancellationToken = default)
        {
            RequireTenant();
            var user = await _context.Users.Include(x => x.Role).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (user == null)
                throw new BusinessException("AUTH_USER_001", "No se encontró el usuario en la empresa actual.", HttpStatusCode.NotFound);

            EnsureCanManageTargetRole(user.Role?.Name ?? string.Empty);

            user.Active = active;
            await _context.SaveChangesAsync(cancellationToken);
            return ToDto(user);
        }

        private async Task<Role> ResolveRoleAsync(int? roleId, string? roleName, CancellationToken cancellationToken)
        {
            Role? role = null;
            if (roleId.HasValue && roleId.Value > 0)
            {
                role = await _context.Roles.FirstOrDefaultAsync(x => x.Id == roleId.Value && x.Active, cancellationToken);
            }
            else if (!string.IsNullOrWhiteSpace(roleName))
            {
                var normalized = roleName.Trim();
                role = await _context.Roles.FirstOrDefaultAsync(x => x.Name == normalized && x.Active, cancellationToken);
            }

            if (role == null || !AllowedRoles.Contains(role.Name, StringComparer.Ordinal))
                throw new BusinessException("AUTH_ROLE_004", "El rol solicitado no está permitido para una empresa.", HttpStatusCode.Forbidden);

            return role;
        }

        private void EnsureCanManageTargetRole(string targetRole)
        {
            if (string.Equals(_currentUser.Role, AppRoles.Supervisor, StringComparison.OrdinalIgnoreCase) &&
                !SupervisorAllowedRoles.Contains(targetRole, StringComparer.OrdinalIgnoreCase))
            {
                throw new BusinessException("AUTH_ROLE_005", "Un supervisor solo puede gestionar usuarios con rol Supervisor o Agente.", HttpStatusCode.Forbidden);
            }
        }

        private int RequireTenant() => _currentUser.TenantId ?? throw new BusinessException("TENANT_CONTEXT_REQUIRED", "El tenant activo es obligatorio.", HttpStatusCode.Forbidden);
        private static UserResponseDto ToDto(User user) => new()
        {
            Id = user.Id, TenantId = user.TenantId, FullName = user.FullName, Username = user.Username,
            Email = user.Email, Role = user.Role?.Name ?? string.Empty, LastLoginDate = user.LastLoginDate
        };
        private static System.Linq.Expressions.Expression<Func<User, UserResponseDto>> ToDtoExpression() => user => new UserResponseDto
        {
            Id = user.Id, TenantId = user.TenantId, FullName = user.FullName, Username = user.Username,
            Email = user.Email, Role = user.Role.Name, LastLoginDate = user.LastLoginDate
        };
    }
}

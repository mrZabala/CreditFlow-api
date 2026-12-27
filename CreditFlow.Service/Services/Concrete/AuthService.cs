using AutoMapper;
using CreditFlow.BussinesLogic.Dtos.Auth;
using CreditFlow.BussinesLogic.Helpers;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Exceptions;
using CreditFlow.Common.Helpers;
using CreditFlow.Common.Services;
using CreditFlow.DataAccess;
using CreditFlow.DataAccess.Repositories.Abstract;
using CreditFlow.Domain.Entities.Auth;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _users;
        private readonly IRoleRepository _roles;
        private readonly CreditFlowDbContext _context;
        private readonly IMapper _mapper;
        private readonly JwtTokenGenerator _tokens;
        private readonly ICurrentUserService _currentUser;

        public AuthService(IUserRepository users, IRoleRepository roles, CreditFlowDbContext context, IMapper mapper, JwtTokenGenerator tokens, ICurrentUserService currentUser)
        {
            _users = users;
            _roles = roles;
            _context = context;
            _mapper = mapper;
            _tokens = tokens;
            _currentUser = currentUser;
        }

        public async Task<IReadOnlyList<RoleResponseDto>> GetRolesAsync(CancellationToken cancellationToken = default)
        {
            var allowed = new[] { AppRoles.TenantAdmin, AppRoles.Supervisor, AppRoles.Collector };
            var roles = await _roles.GetAllAsync(cancellationToken);
            return roles
                .Where(r => r.Active && allowed.Contains(r.Name))
                .Select(role => new RoleResponseDto { Id = role.Id, Name = role.Name, Description = role.Description })
                .ToList();
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterUserDto request, CancellationToken cancellationToken = default)
        {
            if (await _users.ExistsByEmailOrUsernameAsync(request.Email, request.Username, cancellationToken))
                throw ErrorCatalog.Create(ErrorCodes.EmailOrUsernameAlreadyRegistered);
            var role = await _roles.GetByIdAsync(request.RoleId, cancellationToken);
            if (role == null) throw ErrorCatalog.Create(ErrorCodes.RoleNotFound);
            if (role.Name is AppRoles.SuperAdmin)
                throw new BusinessException("AUTH_ROLE_002", "No se puede crear un SuperAdmin desde este endpoint.", System.Net.HttpStatusCode.Forbidden);
            if (!_currentUser.TenantId.HasValue)
                throw new BusinessException("TENANT_CONTEXT_REQUIRED", "El tenant activo es obligatorio para registrar usuarios.", System.Net.HttpStatusCode.Forbidden);

            var user = _mapper.Map<User>(request);
            user.TenantId = _currentUser.TenantId.Value;
            user.PasswordHash = PasswordHasher.Hash(request.Password);
            user.RoleId = role.Id;
            user.Active = true;
            await _users.AddAsync(user, cancellationToken);
            await _users.SaveChangesAsync(cancellationToken);
            return await CreateAuthResponseAsync(user, cancellationToken);
        }

        public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
        {
            var user = await _users.GetByUsernameOrEmailAsync(request.UsernameOrEmail, cancellationToken);
            if (user == null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
                throw ErrorCatalog.Create(ErrorCodes.InvalidCredentials);
            if (!user.Active || user.IsDeleted || user.Tenant == null || !user.Tenant.IsActive)
                throw ErrorCatalog.Create(ErrorCodes.UserInactiveOrBlocked);
            user.LastLoginDate = DateTime.UtcNow;
            var previousCrossTenantMode = _context.AllowCrossTenantOperations;
            _context.AllowCrossTenantOperations = true;
            try
            {
                await _users.SaveChangesAsync(cancellationToken);
            }
            finally
            {
                _context.AllowCrossTenantOperations = previousCrossTenantMode;
            }
            return await CreateAuthResponseAsync(user, cancellationToken);
        }

        public async Task<AuthResponseDto> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
                throw new BusinessException("AUTH_REFRESH_001", "El refresh token es obligatorio.", System.Net.HttpStatusCode.BadRequest);

            var current = await _context.RefreshTokens
                .IgnoreQueryFilters()
                .Include(x => x.User).ThenInclude(x => x.Role)
                .Include(x => x.User).ThenInclude(x => x.Tenant)
                .FirstOrDefaultAsync(x => x.Token == refreshToken && !x.IsRevoked && !x.IsDeleted, cancellationToken);
            if (current == null || current.ExpiresAt <= DateTime.UtcNow || current.User == null || !current.User.Active || current.User.IsDeleted || current.User.Tenant == null || !current.User.Tenant.IsActive)
                throw new BusinessException("AUTH_REFRESH_002", "El refresh token no es válido, ha expirado o la empresa está suspendida.", System.Net.HttpStatusCode.Unauthorized);

            current.IsRevoked = true;
            var response = await CreateAuthResponseAsync(current.User, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return response;
        }

        public async Task RevokeAsync(int userId, string refreshToken, CancellationToken cancellationToken = default)
        {
            var token = await _context.RefreshTokens.FirstOrDefaultAsync(x => x.UserId == userId && x.Token == refreshToken && !x.IsRevoked, cancellationToken);
            if (token == null)
                throw new BusinessException("AUTH_REFRESH_003", "El refresh token no existe.", System.Net.HttpStatusCode.NotFound);
            token.IsRevoked = true;
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<UserResponseDto> UpdateUserRoleAsync(int userId, int roleId, CancellationToken cancellationToken = default)
        {
            var user = await _users.GetByIdAsync(userId, cancellationToken);
            var role = await _roles.GetByIdAsync(roleId, cancellationToken);
            if (user == null || role == null)
                throw new BusinessException("AUTH_ROLE_001", "El usuario o el rol no existe.", System.Net.HttpStatusCode.NotFound);
            if (!string.Equals(_currentUser.Role, AppRoles.SuperAdmin, StringComparison.Ordinal) &&
                string.Equals(role.Name, AppRoles.SuperAdmin, StringComparison.Ordinal))
            {
                throw new BusinessException("AUTH_FORBIDDEN", "Un administrador de empresa no puede asignar el rol SuperAdmin.", System.Net.HttpStatusCode.Forbidden);
            }
            user.RoleId = role.Id;
            _users.Update(user);
            await _users.SaveChangesAsync(cancellationToken);
            return _mapper.Map<UserResponseDto>(user);
        }

        public async Task<UserResponseDto> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default)
        {
            var user = await _users.GetByIdAsync(userId, cancellationToken);
            if (user == null || !user.Active) throw ErrorCatalog.Create(ErrorCodes.UserInactiveOrBlocked);
            return _mapper.Map<UserResponseDto>(user);
        }

        private async Task<AuthResponseDto> CreateAuthResponseAsync(User user, CancellationToken cancellationToken)
        {
            var refreshToken = new RefreshToken
            {
                Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)),
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                User = user,
                Active = true
            };
            _context.RefreshTokens.Add(refreshToken);
            await _context.SaveChangesAsync(cancellationToken);
            return new AuthResponseDto
            {
                Token = _tokens.Generate(user),
                RefreshToken = refreshToken.Token,
                User = _mapper.Map<UserResponseDto>(user)
            };
        }
    }
}

using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using CreditFlow.BussinesLogic.Dtos.Auth;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Helpers;
using CreditFlow.DataAccess;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/auth")]
    [Authorize]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly CreditFlowDbContext _context;
        private readonly IAuditService _audit;
        public AuthController(IAuthService authService, CreditFlowDbContext context, IAuditService audit)
        {
            _authService = authService;
            _context = context;
            _audit = audit;
        }

        [HttpGet("roles")]
        [AllowAnonymous]
        public Task<IReadOnlyList<RoleResponseDto>> Roles(CancellationToken cancellationToken)
            => _authService.GetRolesAsync(cancellationToken);

        [HttpPost("register")]
        [Authorize(Policy = SecurityPolicies.AdminOnly)]
        public Task<AuthResponseDto> Register(RegisterUserDto request, CancellationToken cancellationToken)
            => _authService.RegisterAsync(request, cancellationToken);

        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting("AuthPolicy")]
        public async Task<AuthResponseDto> Login(LoginRequestDto request, CancellationToken cancellationToken)
        {
            var res = await _authService.LoginAsync(request, cancellationToken);
            await _audit.LogAsync("Seguridad", "LoginSuccess", "User", res.User.Id.ToString(),
                $"Inicio de sesión exitoso de {res.User.Username} ({res.User.Role}).",
                overrideTenantId: res.User.TenantId,
                overrideUserId: res.User.Id,
                overrideUserName: res.User.Username,
                overrideUserRole: res.User.Role,
                cancellationToken: cancellationToken);
            return res;
        }

        [HttpPost("refresh")]
        [AllowAnonymous]
        [EnableRateLimiting("AuthPolicy")]
        public Task<AuthResponseDto> Refresh(RefreshTokenRequestDto request, CancellationToken cancellationToken)
            => _authService.RefreshAsync(request.RefreshToken, cancellationToken);

        [HttpPost("revoke")]
        public async Task<IActionResult> Revoke(RefreshTokenRequestDto request, CancellationToken cancellationToken)
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("UserId");
            if (claim == null || !int.TryParse(claim.Value, out var userId))
                return Unauthorized();
            await _authService.RevokeAsync(userId, request.RefreshToken, cancellationToken);
            return NoContent();
        }

        [HttpPut("users/{id:int}/role")]
        [Authorize(Policy = SecurityPolicies.AdminOnly)]
        public async Task<UserResponseDto> UpdateRole(int id, UpdateUserRoleDto request, CancellationToken cancellationToken)
        {
            var res = await _authService.UpdateUserRoleAsync(id, request.RoleId, cancellationToken);
            await _audit.LogAsync("Seguridad", "UpdateUserRole", "User", id.ToString(),
                $"Actualizó el rol del usuario {res.Username} a {res.Role}.",
                newValues: new { userId = id, request.RoleId, res.Role },
                cancellationToken: cancellationToken);
            return res;
        }

        [HttpGet("me")]
        [Authorize]
        public Task<UserResponseDto> Me(CancellationToken cancellationToken)
        {
            var claim = User.FindFirst("UserId") ?? User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst(ClaimTypes.Name);
            if (claim == null || !int.TryParse(claim.Value, out var userId)) return Task.FromException<UserResponseDto>(new System.UnauthorizedAccessException("Token inválido."));
            return _authService.GetCurrentUserAsync(userId, cancellationToken);
        }

        [HttpPost("change-password")]
        [Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request, CancellationToken cancellationToken)
        {
            var claim = User.FindFirst("UserId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
            if (claim == null || !int.TryParse(claim.Value, out var userId))
                return Unauthorized();

            if (request == null || string.IsNullOrWhiteSpace(request.CurrentPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
                return BadRequest(new { code = "AUTH_PWD_001", message = "Contraseña actual y nueva son requeridas." });

            if (request.NewPassword.Trim().Length < 8)
                return BadRequest(new { code = "AUTH_PWD_002", message = "La nueva contraseña debe tener al menos 8 caracteres." });

            var user = await _context.Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted && u.Active, cancellationToken);
            if (user == null) return Unauthorized();

            if (!PasswordHasher.Verify(request.CurrentPassword, user.PasswordHash))
                return BadRequest(new { code = "AUTH_PWD_003", message = "La contraseña actual es incorrecta." });

            user.PasswordHash = PasswordHasher.Hash(request.NewPassword.Trim());

            // Revocar todos los refresh tokens activos del usuario
            var activeTokens = await _context.RefreshTokens.IgnoreQueryFilters()
                .Where(rt => rt.UserId == userId && !rt.IsRevoked)
                .ToListAsync(cancellationToken);
            foreach (var rt in activeTokens)
                rt.IsRevoked = true;

            await _context.SaveChangesAsync(cancellationToken);
            return Ok(new { message = "Contraseña actualizada correctamente." });
        }

        [HttpPost("forgot-password")]
        [AllowAnonymous]
        [EnableRateLimiting("AuthPolicy")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDto request, CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email))
                return BadRequest(new { message = "El correo electrónico es requerido." });

            var normalized = request.Email.Trim().ToLowerInvariant();
            _context.AllowCrossTenantOperations = true;
            var user = await _context.Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Email.ToLower() == normalized && !u.IsDeleted && u.Active, cancellationToken);

            if (user != null)
            {
                var rawToken = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
                var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant();

                _context.PasswordResetTokens.Add(new CreditFlow.Domain.Entities.Auth.PasswordResetToken
                {
                    UserId = user.Id,
                    TokenHash = hash,
                    ExpiresAt = System.DateTime.UtcNow.AddHours(2),
                    IsUsed = false,
                    Active = true
                });

                if (user.TenantId > 0)
                {
                    var anyClientId = await _context.Clients.IgnoreQueryFilters()
                        .Where(c => c.TenantId == user.TenantId && !c.IsDeleted)
                        .Select(c => c.Id)
                        .FirstOrDefaultAsync(cancellationToken);

                    if (anyClientId > 0)
                    {
                        _context.NotificationLogs.Add(new CreditFlow.Domain.Entities.NotificationLog
                        {
                            TenantId = user.TenantId,
                            ClientId = anyClientId,
                            Channel = CreditFlow.Common.Enums.CollectionChannel.Email,
                            Recipient = user.Email,
                            Subject = "Recuperación de contraseña - CreditFlow",
                            Message = $"Usa este código para restablecer tu contraseña en /reset-password (válido por 2 horas): {rawToken}",
                            Status = "Queued",
                            Active = true
                        });
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);
            }

            return Ok(new { message = "Si el correo existe en CreditFlow, hemos enviado las instrucciones para restablecer tu contraseña." });
        }

        [HttpPost("reset-password")]
        [AllowAnonymous]
        [EnableRateLimiting("AuthPolicy")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequestDto request, CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrWhiteSpace(request.NewPassword))
                return BadRequest(new { message = "Token y nueva contraseña son requeridos." });

            if (request.NewPassword.Trim().Length < 8)
                return BadRequest(new { message = "La nueva contraseña debe tener al menos 8 caracteres." });

            var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(request.Token.Trim()))).ToLowerInvariant();
            _context.AllowCrossTenantOperations = true;

            var reset = await _context.PasswordResetTokens.IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.TokenHash == hash && !t.IsUsed && !t.IsDeleted && t.ExpiresAt > System.DateTime.UtcNow, cancellationToken);

            if (reset == null)
                return BadRequest(new { message = "El token de recuperación es inválido o ha expirado." });

            var user = await _context.Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Id == reset.UserId && !u.IsDeleted && u.Active, cancellationToken);
            if (user == null)
                return BadRequest(new { message = "Usuario no válido." });

            user.PasswordHash = PasswordHasher.Hash(request.NewPassword.Trim());
            reset.IsUsed = true;
            reset.UsedAt = System.DateTime.UtcNow;

            var activeTokens = await _context.RefreshTokens.IgnoreQueryFilters()
                .Where(rt => rt.UserId == user.Id && !rt.IsRevoked)
                .ToListAsync(cancellationToken);
            foreach (var rt in activeTokens)
                rt.IsRevoked = true;

            await _context.SaveChangesAsync(cancellationToken);
            return Ok(new { message = "Contraseña restablecida correctamente. Ya puedes iniciar sesión." });
        }
    }

    public sealed class ChangePasswordRequestDto
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    public sealed class ForgotPasswordRequestDto
    {
        public string Email { get; set; } = string.Empty;
    }

    public sealed class ResetPasswordRequestDto
    {
        public string Token { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }
}

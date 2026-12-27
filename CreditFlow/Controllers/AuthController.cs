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
        public AuthController(IAuthService authService, CreditFlowDbContext context)
        {
            _authService = authService;
            _context = context;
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
        public Task<AuthResponseDto> Login(LoginRequestDto request, CancellationToken cancellationToken) 
            => _authService.LoginAsync(request, cancellationToken);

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
        public Task<UserResponseDto> UpdateRole(int id, UpdateUserRoleDto request, CancellationToken cancellationToken)
            => _authService.UpdateUserRoleAsync(id, request.RoleId, cancellationToken);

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
    }

    public sealed class ChangePasswordRequestDto
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }
}

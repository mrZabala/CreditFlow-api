using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using CreditFlow.BussinesLogic.Dtos.Auth;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/auth")]
    [Authorize]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        public AuthController(IAuthService authService) { _authService = authService; }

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
        public Task<AuthResponseDto> Login(LoginRequestDto request, CancellationToken cancellationToken) 
            => _authService.LoginAsync(request, cancellationToken);

        [HttpPost("refresh")]
        [AllowAnonymous]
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
    }
}

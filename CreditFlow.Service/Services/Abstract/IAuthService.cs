using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CreditFlow.BussinesLogic.Dtos.Auth;
namespace CreditFlow.BussinesLogic.Services.Abstract
{
    public interface IAuthService
    {
        Task<AuthResponseDto> RegisterAsync(RegisterUserDto request, CancellationToken cancellationToken = default);
        Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
        Task<UserResponseDto> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<RoleResponseDto>> GetRolesAsync(CancellationToken cancellationToken = default);
        Task<AuthResponseDto> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default);
        Task RevokeAsync(int userId, string refreshToken, CancellationToken cancellationToken = default);
        Task<UserResponseDto> UpdateUserRoleAsync(int userId, int roleId, CancellationToken cancellationToken = default);
    }
}

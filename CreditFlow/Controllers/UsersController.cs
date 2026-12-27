using CreditFlow.BussinesLogic.Dtos.Auth;
using CreditFlow.BussinesLogic.Dtos.Users;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/users")]
    [Authorize(Policy = SecurityPolicies.CanManageUsers)]
    public class UsersController : ControllerBase
    {
        private readonly ITenantUserService _userService;
        private readonly IUserManagementService _managementService;
        private readonly IAuditService _audit;

        public UsersController(ITenantUserService userService, IUserManagementService managementService, IAuditService audit)
        {
            _userService = userService;
            _managementService = managementService;
            _audit = audit;
        }

        [HttpGet("paged")]
        public Task<CreditFlow.Common.Models.PagedResponseDto<ManagedUserDto>> GetPaged([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] string? role = null, [FromQuery] bool includeArchived = false, CancellationToken cancellationToken = default)
            => _managementService.GetPagedAsync(pageNumber, pageSize, search, role, includeArchived, cancellationToken);

        [HttpGet("collectors")]
        [Authorize(Policy = SecurityPolicies.CanManageTeams)]
        public Task<IReadOnlyList<CollectorOptionDto>> Collectors(CancellationToken cancellationToken) => _managementService.GetCollectorsAsync(cancellationToken);

        [HttpGet("{id:int}")]
        public Task<ManagedUserDto> Get(int id, CancellationToken cancellationToken) => _managementService.GetAsync(id, cancellationToken);

        [HttpPatch("{id:int}/archive")]
        public async Task<IActionResult> Archive(int id, CancellationToken cancellationToken) { await _managementService.ArchiveAsync(id, cancellationToken); return NoContent(); }

        [HttpPatch("{id:int}/restore")]
        public Task<ManagedUserDto> Restore(int id, CancellationToken cancellationToken) => _managementService.RestoreAsync(id, cancellationToken);

        [HttpPut("{id:int}/goal")]
        [Authorize(Policy = SecurityPolicies.CanManageTeams)]
        public Task<CreditFlow.BussinesLogic.Dtos.Teams.TeamMemberPerformanceDto> Goal(int id, AssignCollectorGoalRequestDto request, CancellationToken cancellationToken) => _managementService.AssignGoalAsync(id, request, cancellationToken);

        [HttpGet]
        public Task<IReadOnlyList<UserResponseDto>> GetAll(CancellationToken cancellationToken)
            => _userService.GetAllAsync(cancellationToken);

        [HttpPost]
        public async Task<UserResponseDto> Create(CreateTenantUserDto request, CancellationToken cancellationToken)
        {
            var created = await _userService.CreateAsync(request, cancellationToken);
            await _audit.LogAsync("Usuarios", "CreateUser", "User", created.Id.ToString(),
                $"Creó el usuario @{created.Username} ({created.Role}).",
                newValues: new { created.Id, created.Username, created.Email, created.Role },
                cancellationToken: cancellationToken);
            return created;
        }

        [HttpPut("{id:int}")]
        public async Task<UserResponseDto> Update(int id, UpdateTenantUserDto request, CancellationToken cancellationToken)
        {
            var updated = await _userService.UpdateAsync(id, request, cancellationToken);
            await _audit.LogAsync("Usuarios", "UpdateUser", "User", id.ToString(),
                $"Actualizó el usuario @{updated.Username} ({updated.Role}).",
                newValues: new { id, updated.FullName, updated.Email, updated.Role },
                cancellationToken: cancellationToken);
            return updated;
        }

        [HttpPatch("{id:int}/toggle-active")]
        public Task<UserResponseDto> SetActive(int id, ToggleUserActiveDto request, CancellationToken cancellationToken)
            => _userService.SetActiveAsync(id, request.Active, cancellationToken);
    }
}

using CreditFlow.BussinesLogic.Dtos.Teams;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditFlow.Controllers
{
    [ApiController, Route("api/teams"), Authorize]
    public class TeamsController : ControllerBase
    {
        private readonly ITeamService _service;
        public TeamsController(ITeamService service) => _service = service;
        [HttpGet, Authorize(Policy = SecurityPolicies.CanViewTeamPerformance)] public Task<IReadOnlyList<CollectorTeamDto>> Get(CancellationToken cancellationToken) => _service.GetAllAsync(cancellationToken);
        [HttpGet("performance"), Authorize(Policy = SecurityPolicies.CanViewTeamPerformance)] public Task<TeamPerformanceDashboardDto> Performance(CancellationToken cancellationToken) => _service.GetPerformanceAsync(cancellationToken);
        [HttpPost, Authorize(Policy = SecurityPolicies.CanManageTeams)] public Task<CollectorTeamDto> Create(CreateTeamRequestDto request, CancellationToken cancellationToken) => _service.CreateAsync(request, cancellationToken);
        [HttpPut("{id:int}"), Authorize(Policy = SecurityPolicies.CanManageTeams)] public Task<CollectorTeamDto> Update(int id, UpdateTeamRequestDto request, CancellationToken cancellationToken) => _service.UpdateAsync(id, request, cancellationToken);
        [HttpPatch("{id:int}/archive"), Authorize(Policy = SecurityPolicies.CanManageTeams)] public async Task<IActionResult> Archive(int id, CancellationToken cancellationToken) { await _service.ArchiveAsync(id, cancellationToken); return NoContent(); }
    }
}

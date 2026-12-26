using CreditFlow.BussinesLogic.Dtos.Bpo;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/card-leads")]
    [Authorize]
    public class CardLeadsController : ControllerBase
    {
        private readonly IBpoCrmService _bpo;
        public CardLeadsController(IBpoCrmService bpo) => _bpo = bpo;

        [HttpGet, Authorize(Policy = SecurityPolicies.CanManageCardSales)]
        public Task<IReadOnlyList<CardLeadDto>> GetAll(
            [FromQuery] CardLeadStage? stage = null,
            [FromQuery] int? bankId = null,
            [FromQuery] int? assignedAgentId = null,
            [FromQuery] string? search = null,
            CancellationToken ct = default)
            => _bpo.GetCardLeadsAsync(stage, bankId, assignedAgentId, search, ct);

        [HttpPost, Authorize(Policy = SecurityPolicies.CanManageCardSales)]
        public Task<CardLeadDto> Create(CreateCardLeadRequestDto request, CancellationToken ct)
            => _bpo.CreateCardLeadAsync(request, ct);

        [HttpPatch("{id:int}/stage"), Authorize(Policy = SecurityPolicies.CanManageCardSales)]
        public Task<CardLeadDto> MoveStage(int id, MoveCardLeadStageRequestDto request, CancellationToken ct)
            => _bpo.MoveCardLeadStageAsync(id, request, ct);

        [HttpPatch("{id:int}/assign"), Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public Task<CardLeadDto> Assign(int id, AssignCardLeadRequestDto request, CancellationToken ct)
            => _bpo.AssignCardLeadAsync(id, request.AgentId, ct);

        [HttpPost("assign-bulk"), Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public async Task<IActionResult> BulkAssign(BulkAssignCardLeadsRequestDto request, CancellationToken ct)
        {
            var count = await _bpo.BulkAssignCardLeadsAsync(request, ct);
            return Ok(new { assignedCount = count });
        }

        [HttpPost("{id:int}/validate"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<CardLeadDto> Validate(int id, CancellationToken ct)
            => _bpo.ValidateCardLeadAsync(id, ct);
    }
}

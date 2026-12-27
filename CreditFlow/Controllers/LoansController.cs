using CreditFlow.BussinesLogic.Dtos.Loans;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Enums;
using CreditFlow.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/loans")]
    [Authorize(Policy = SecurityPolicies.CanViewReports)]
    public class LoansController : ControllerBase
    {
        private readonly ILoanService _loanService;

        public LoansController(ILoanService loanService) => _loanService = loanService;

        [HttpGet]
        public Task<IReadOnlyList<LoanResponseDto>> GetAll(CancellationToken cancellationToken)
            => _loanService.GetAllAsync(cancellationToken);

        [HttpGet("{id:int}")]
        public Task<LoanDetailResponseDto> GetById(int id, CancellationToken cancellationToken)
            => _loanService.GetByIdAsync(id, cancellationToken);

        [HttpGet("client/{clientId:int}")]
        public Task<IReadOnlyList<LoanResponseDto>> GetByClient(int clientId, CancellationToken cancellationToken)
            => _loanService.GetByClientIdAsync(clientId, cancellationToken);

        [HttpGet("paged")]
        public Task<PagedResponseDto<LoanResponseDto>> GetPaged([FromQuery] PagedRequestDto request, [FromQuery] LoanStatus? status, [FromQuery] int? clientId, CancellationToken cancellationToken)
            => _loanService.GetPagedAsync(request, status, clientId, cancellationToken);

        [HttpPost]
        [Authorize(Policy = SecurityPolicies.CanManageCredits)]
        public Task<LoanDetailResponseDto> Create(CreateLoanDto request, CancellationToken cancellationToken)
            => _loanService.CreateAsync(request, CurrentUser(), cancellationToken);

        [HttpPost("simulate")]
        [Authorize(Policy = SecurityPolicies.CanManageCredits)]
        public Task<LoanSimulationResponseDto> Simulate(SimulateLoanDto request, CancellationToken cancellationToken)
            => _loanService.SimulateAsync(request, cancellationToken);

        [HttpGet("approval-limit")]
        [Authorize(Policy = SecurityPolicies.CanManageCredits)]
        public async Task<IActionResult> GetApprovalLimit(CancellationToken cancellationToken)
        {
            var limit = await _loanService.GetAnalystMaxApprovalAmountAsync(cancellationToken);
            return Ok(new { analystMaxApprovalAmount = limit });
        }

        private string CurrentUser() => User.FindFirstValue(ClaimTypes.Name) ?? User.Identity?.Name ?? "SYSTEM";
    }
}

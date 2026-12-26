using CreditFlow.BussinesLogic.Dtos.Portfolios;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/portfolios")]
    [Authorize]
    public class PortfoliosController : ControllerBase
    {
        private readonly IPortfolioService _service;
        public PortfoliosController(IPortfolioService service) => _service = service;

        [HttpPost("preview"), Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public Task<PortfolioPreviewResponseDto> Preview(IFormFile file, CancellationToken cancellationToken) => _service.PreviewAsync(file, cancellationToken);
        [HttpPost("import"), Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public Task<PortfolioBatchDto> Import(IFormFile file, [FromForm] string name, [FromForm] string sourceEntity, [FromForm] string currency, [FromForm] PortfolioCollectionType collectionType, [FromForm] string? columnMappingJson, [FromForm] int? bankId = null, CancellationToken cancellationToken = default) => _service.ImportAsync(file, name, sourceEntity, currency, collectionType, columnMappingJson, bankId, cancellationToken);
        [HttpGet("paged"), Authorize(Policy = SecurityPolicies.CanViewAllPortfolios)]
        public Task<CreditFlow.Common.Models.PagedResponseDto<PortfolioBatchDto>> Paged([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, CancellationToken cancellationToken = default) => _service.GetPagedAsync(pageNumber, pageSize, search, cancellationToken);
        [HttpGet("mapping-templates"), Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public Task<IReadOnlyList<PortfolioMappingTemplateDto>> Templates(CancellationToken cancellationToken) => _service.GetTemplatesAsync(cancellationToken);
        [HttpDelete("mapping-templates/{id:int}"), Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public async Task<IActionResult> DeleteTemplate(int id, CancellationToken cancellationToken) { await _service.DeleteTemplateAsync(id, cancellationToken); return NoContent(); }
        [HttpGet("{id:int}"), Authorize(Policy = SecurityPolicies.CanViewAllPortfolios)]
        public Task<PortfolioBatchDto> Get(int id, CancellationToken cancellationToken) => _service.GetAsync(id, cancellationToken);
        [HttpGet("{id:int}/accounts"), Authorize(Policy = SecurityPolicies.CanViewAllPortfolios)]
        public Task<CreditFlow.Common.Models.PagedResponseDto<PortfolioAccountDto>> Accounts(int id, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, CancellationToken cancellationToken = default) => _service.GetAccountsAsync(id, pageNumber, pageSize, search, cancellationToken);
        [HttpPost("{id:int}/assign"), Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public Task<AssignPortfolioResponseDto> Assign(int id, AssignPortfolioRequestDto request, CancellationToken cancellationToken) => _service.AssignAsync(id, request, cancellationToken);
        [HttpPatch("{id:int}/archive"), Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public async Task<IActionResult> Archive(int id, CancellationToken cancellationToken) { await _service.ArchiveAsync(id, cancellationToken); return NoContent(); }
        [HttpGet("my-summary"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<MyPortfolioSummaryDto> MySummary(CancellationToken cancellationToken) => _service.GetMySummaryAsync(cancellationToken);
        [HttpGet("my-assignments"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<CreditFlow.Common.Models.PagedResponseDto<PortfolioAccountDto>> MyAssignments([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] PortfolioAccountStatus? status = null, [FromQuery] string? quickFilter = null, CancellationToken cancellationToken = default) => _service.GetMyAssignmentsAsync(pageNumber, pageSize, search, status, quickFilter, cancellationToken);
        [HttpGet("my-queue"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<MyPortfolioQueueDto> MyQueue([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] PortfolioAccountStatus? status = null, [FromQuery] string? quickFilter = null, CancellationToken cancellationToken = default) => _service.GetMyQueueAsync(pageNumber, pageSize, search, status, quickFilter, cancellationToken);
        [HttpGet("accounts/{accountId:int}/actions")]
        public Task<IReadOnlyList<PortfolioAccountActionDto>> Actions(int accountId, CancellationToken cancellationToken) => _service.GetActionsAsync(accountId, cancellationToken);
        [HttpPost("accounts/{accountId:int}/actions"), Authorize(Policy = SecurityPolicies.CanManageCollections)]
        public Task<PortfolioAccountActionDto> AddAction(int accountId, LogAccountActionRequestDto request, CancellationToken cancellationToken) => _service.AddActionAsync(accountId, request, cancellationToken);
        [HttpPatch("accounts/{accountId:int}/reassign"), Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public Task<PortfolioAccountDto> Reassign(int accountId, ReassignAccountRequestDto request, CancellationToken cancellationToken) => _service.ReassignAccountAsync(accountId, request.CollectorId, cancellationToken);
        [HttpPost("accounts/reassign-bulk"), Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public async Task<IActionResult> BulkReassign(BulkReassignAccountsRequestDto request, CancellationToken cancellationToken)
        {
            var reassigned = await _service.BulkReassignAccountsAsync(request, cancellationToken);
            return Ok(new { reassignedCount = reassigned });
        }
        [HttpGet("accounts/{accountId:int}/payment-plan")]
        public Task<PortfolioPaymentPlanDto?> GetPaymentPlan(int accountId, CancellationToken cancellationToken) => _service.GetPaymentPlanAsync(accountId, cancellationToken);
        [HttpPost("accounts/{accountId:int}/payment-plan"), Authorize(Policy = SecurityPolicies.CanManageCollections)]
        public Task<PortfolioPaymentPlanDto> CreatePaymentPlan(int accountId, CreatePaymentPlanRequestDto request, CancellationToken cancellationToken) => _service.CreatePaymentPlanAsync(accountId, request, cancellationToken);
        [HttpGet("accounts/{accountId:int}/payments")]
        public Task<IReadOnlyList<PortfolioAccountPaymentDto>> GetPayments(int accountId, CancellationToken cancellationToken) => _service.GetAccountPaymentsAsync(accountId, cancellationToken);
        [HttpPost("accounts/{accountId:int}/payments"), Authorize(Policy = SecurityPolicies.CanRegisterPayments)]
        public Task<PortfolioAccountPaymentDto> RegisterPayment(int accountId, RegisterAccountPaymentRequestDto request, CancellationToken cancellationToken) => _service.RegisterAccountPaymentAsync(accountId, request, cancellationToken);
        [HttpGet("payments/reported"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<IReadOnlyList<PortfolioAccountPaymentDto>> GetReportedPayments([FromQuery] PaymentReconciliationStatus? status = null, CancellationToken cancellationToken = default) => _service.GetReportedPaymentsAsync(status, cancellationToken);
        [HttpPost("payments/{paymentId:int}/reconcile"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<PortfolioAccountPaymentDto> ReconcilePayment(int paymentId, CancellationToken cancellationToken) => _service.ReconcilePaymentAsync(paymentId, cancellationToken);
        [HttpPost("payments/{paymentId:int}/reject"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<PortfolioAccountPaymentDto> RejectReportedPayment(int paymentId, RejectPaymentRequestDto request, CancellationToken cancellationToken) => _service.RejectReportedPaymentAsync(paymentId, request.Reason, cancellationToken);
        [HttpPost("accounts/payments/{paymentId:int}/reverse"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<PortfolioAccountPaymentDto> ReversePayment(int paymentId, [FromQuery] string reason, CancellationToken cancellationToken) => _service.ReverseAccountPaymentAsync(paymentId, reason, cancellationToken);
        [HttpPost("accounts/{accountId:int}/status"), Authorize(Policy = SecurityPolicies.CanManageCollections)]
        public Task<PortfolioAccountDto> TransitionStatus(int accountId, TransitionCaseStatusRequestDto request, CancellationToken cancellationToken) => _service.TransitionLifecycleStatusAsync(accountId, request, cancellationToken);
        [HttpPost("accounts/{accountId:int}/reopen"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<PortfolioAccountDto> ReopenCase(int accountId, ReopenCaseRequestDto request, CancellationToken cancellationToken) => _service.ReopenCaseAsync(accountId, request, cancellationToken);
        [HttpGet("escalations"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<IReadOnlyList<PortfolioAccountDto>> Escalations(CancellationToken cancellationToken) => _service.GetEscalationsAsync(cancellationToken);
        [HttpGet("pending-approvals"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<IReadOnlyList<PortfolioPaymentPlanDto>> PendingApprovals(CancellationToken cancellationToken) => _service.GetPendingApprovalsAsync(cancellationToken);
        [HttpPost("payment-plans/{planId:int}/approve"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<PortfolioPaymentPlanDto> ApprovePlan(int planId, CancellationToken cancellationToken) => _service.ApprovePaymentPlanAsync(planId, cancellationToken);
        [HttpPost("payment-plans/{planId:int}/reject"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<PortfolioPaymentPlanDto> RejectPlan(int planId, RejectPaymentPlanRequestDto request, CancellationToken cancellationToken) => _service.RejectPaymentPlanAsync(planId, request.Reason, cancellationToken);
        [HttpGet("audit-logs"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<IReadOnlyList<PortfolioAuditLogDto>> AuditLogs([FromQuery] int take = 50, CancellationToken cancellationToken = default) => _service.GetAuditLogsAsync(take, cancellationToken);
        [HttpGet("stale-cases"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<IReadOnlyList<StaleCaseAlertDto>> StaleCases(CancellationToken cancellationToken) => _service.GetStaleCasesAsync(cancellationToken);
    }
}

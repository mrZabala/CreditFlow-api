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
        private readonly IAuditService _audit;
        public PortfoliosController(IPortfolioService service, IAuditService audit)
        {
            _service = service;
            _audit = audit;
        }

        [HttpPost("preview"), Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public Task<PortfolioPreviewResponseDto> Preview(IFormFile file, CancellationToken cancellationToken) => _service.PreviewAsync(file, cancellationToken);
        [HttpPost("import"), Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public async Task<PortfolioBatchDto> Import(IFormFile file, [FromForm] string name, [FromForm] string sourceEntity, [FromForm] string currency, [FromForm] PortfolioCollectionType collectionType, [FromForm] string? columnMappingJson, [FromForm] int? bankId = null, CancellationToken cancellationToken = default)
        {
            var res = await _service.ImportAsync(file, name, sourceEntity, currency, collectionType, columnMappingJson, bankId, cancellationToken);
            await _audit.LogAsync("Carteras", "ImportBatch", "PortfolioBatch", res.Id.ToString(),
                $"Confirmó carga de cartera '{res.Name}' ({res.FileName}): {res.TotalRecords} filas ({res.CreatedRecords} nuevas, {res.UpdatedRecords} actualizadas, {res.SkippedDuplicates} duplicadas, {res.InvalidRecords} errores).",
                newValues: new { res.Id, res.BatchCode, res.TotalRecords, res.ValidRecords, res.CreatedRecords, res.UpdatedRecords, res.SkippedDuplicates, res.InvalidRecords, res.TotalDebtAmount },
                cancellationToken: cancellationToken);
            return res;
        }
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
        public async Task<AssignPortfolioResponseDto> Assign(int id, AssignPortfolioRequestDto request, CancellationToken cancellationToken)
        {
            var res = await _service.AssignAsync(id, request, cancellationToken);
            await _audit.LogAsync("Asignacion", "AssignBatch", "PortfolioBatch", id.ToString(),
                $"Asignó {res.AssignedTotal} cuenta(s) del lote #{id} usando estrategia {request.Strategy}.",
                newValues: new { batchId = id, res.AssignedTotal, strategy = request.Strategy.ToString() },
                cancellationToken: cancellationToken);
            return res;
        }
        [HttpPatch("{id:int}/archive"), Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public async Task<IActionResult> Archive(int id, CancellationToken cancellationToken)
        {
            await _service.ArchiveAsync(id, cancellationToken);
            await _audit.LogAsync("Carteras", "ArchiveBatch", "PortfolioBatch", id.ToString(), $"Archivó/devolvió el lote #{id}.", cancellationToken: cancellationToken);
            return NoContent();
        }
        [HttpGet("my-summary"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<MyPortfolioSummaryDto> MySummary(CancellationToken cancellationToken) => _service.GetMySummaryAsync(cancellationToken);
        [HttpGet("my-assignments"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<CreditFlow.Common.Models.PagedResponseDto<PortfolioAccountDto>> MyAssignments([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] PortfolioAccountStatus? status = null, [FromQuery] string? quickFilter = null, CancellationToken cancellationToken = default) => _service.GetMyAssignmentsAsync(pageNumber, pageSize, search, status, quickFilter, cancellationToken);
        [HttpGet("my-queue"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<MyPortfolioQueueDto> MyQueue([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] PortfolioAccountStatus? status = null, [FromQuery] string? quickFilter = null, CancellationToken cancellationToken = default) => _service.GetMyQueueAsync(pageNumber, pageSize, search, status, quickFilter, cancellationToken);
        [HttpGet("accounts/{accountId:int}/actions")]
        public Task<IReadOnlyList<PortfolioAccountActionDto>> Actions(int accountId, CancellationToken cancellationToken) => _service.GetActionsAsync(accountId, cancellationToken);
        [HttpPost("accounts/{accountId:int}/actions"), Authorize(Policy = SecurityPolicies.CanManageCollections)]
        public async Task<PortfolioAccountActionDto> AddAction(int accountId, LogAccountActionRequestDto request, CancellationToken cancellationToken)
        {
            var res = await _service.AddActionAsync(accountId, request, cancellationToken);
            await _audit.LogAsync("Cobranza", "LogAction", "PortfolioAccount", accountId.ToString(),
                $"Registró gestión ({request.Channel}) en cuenta #{accountId}.",
                newValues: new { accountId, channel = request.Channel.ToString(), request.DispositionId, request.PromisedAmount, request.PromiseDate },
                cancellationToken: cancellationToken);
            return res;
        }
        [HttpPatch("accounts/{accountId:int}/reassign"), Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public async Task<PortfolioAccountDto> Reassign(int accountId, ReassignAccountRequestDto request, CancellationToken cancellationToken)
        {
            var res = await _service.ReassignAccountAsync(accountId, request.CollectorId, cancellationToken);
            await _audit.LogAsync("Asignacion", "ReassignAccount", "PortfolioAccount", accountId.ToString(),
                $"Reasignó cuenta #{accountId} ({res.ExternalAccountNumber}) al agente {res.AssignedCollectorName ?? request.CollectorId.ToString()}.",
                newValues: new { accountId, request.CollectorId, res.AssignedCollectorName },
                cancellationToken: cancellationToken);
            return res;
        }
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
        public async Task<PortfolioAccountPaymentDto> RegisterPayment(int accountId, RegisterAccountPaymentRequestDto request, CancellationToken cancellationToken)
        {
            var res = await _service.RegisterAccountPaymentAsync(accountId, request, cancellationToken);
            await _audit.LogAsync("Pagos", "RegisterPayment", "PortfolioAccount", accountId.ToString(),
                $"Registró pago {res.ReceiptNumber} por {res.Amount:N2} en cuenta #{accountId}.",
                newValues: new { res.Id, res.ReceiptNumber, res.Amount, res.PaymentMethod, res.ReferenceNumber },
                cancellationToken: cancellationToken);
            return res;
        }
        [HttpGet("payments/reported"), Authorize(Policy = SecurityPolicies.CanViewAllPortfolios)]
        public Task<IReadOnlyList<PortfolioAccountPaymentDto>> GetReportedPayments([FromQuery] PaymentReconciliationStatus? status = null, CancellationToken cancellationToken = default) => _service.GetReportedPaymentsAsync(status, cancellationToken);
        [HttpPost("payments/{paymentId:int}/reconcile"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public async Task<PortfolioAccountPaymentDto> ReconcilePayment(int paymentId, CancellationToken cancellationToken)
        {
            var res = await _service.ReconcilePaymentAsync(paymentId, cancellationToken);
            await _audit.LogAsync("Pagos", "ReconcilePayment", "PortfolioAccountPayment", paymentId.ToString(),
                $"Concilió pago #{paymentId} ({res.ReceiptNumber}) por {res.Amount:N2}.",
                newValues: new { res.Id, res.ReceiptNumber, res.Amount, status = "Reconciled" },
                cancellationToken: cancellationToken);
            return res;
        }
        [HttpPost("payments/{paymentId:int}/reject"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public async Task<PortfolioAccountPaymentDto> RejectReportedPayment(int paymentId, RejectPaymentRequestDto request, CancellationToken cancellationToken)
        {
            var res = await _service.RejectReportedPaymentAsync(paymentId, request.Reason, cancellationToken);
            await _audit.LogAsync("Pagos", "RejectPayment", "PortfolioAccountPayment", paymentId.ToString(),
                $"Rechazó pago #{paymentId} ({res.ReceiptNumber}). Motivo: {request.Reason}",
                newValues: new { res.Id, res.ReceiptNumber, request.Reason, status = "Rejected" },
                cancellationToken: cancellationToken);
            return res;
        }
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

using CreditFlow.BussinesLogic.Dtos.Bpo;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Cryptography;
using System.Text;

namespace CreditFlow.Controllers
{
    [ApiController]
    public class EnterpriseBpoController : ControllerBase
    {
        private readonly IEnterpriseBpoService _service;
        private readonly IConfiguration _configuration;
        public EnterpriseBpoController(IEnterpriseBpoService service, IConfiguration configuration)
        {
            _service = service;
            _configuration = configuration;
        }

        // 1. Power Dialer
        [HttpGet("api/enterprise/power-dialer/next"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<PowerDialerNextDto> NextCase([FromQuery] int? currentClientId = null, CancellationToken ct = default)
            => _service.GetNextPowerDialerCaseAsync(currentClientId, ct);

        // 2. Banking Compliance Check
        [HttpGet("api/enterprise/compliance/check/{clientId:int}"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<ComplianceCheckDto> CheckCompliance(int clientId, CancellationToken ct)
            => _service.CheckClientComplianceAsync(clientId, ct);

        // 3. Batch Bank Payment Reconciliation
        [HttpPost("api/enterprise/payments/reconcile-file"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<BatchReconciliationResultDto> ReconcileFile(IFormFile file, CancellationToken ct)
            => _service.ReconcileBankFileAsync(file, ct);

        // 4. Bank Return File Export (CSV)
        [HttpGet("api/enterprise/exports/bank-return"), Authorize(Policy = SecurityPolicies.CanExportReports)]
        public async Task<IActionResult> ExportBankReturn([FromQuery] int? bankId = null, [FromQuery] int? batchId = null, CancellationToken ct = default)
        {
            var (content, fileName) = await _service.ExportBankReturnCsvAsync(bankId, batchId, ct);
            return File(content, "text/csv; charset=utf-8", fileName);
        }

        // 5. QA Evaluations
        [HttpGet("api/enterprise/qa/candidates"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<IReadOnlyList<QaActionCandidateDto>> QaCandidates([FromQuery] int take = 40, CancellationToken ct = default)
            => _service.GetQaCandidatesAsync(take, ct);

        [HttpGet("api/enterprise/qa"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<IReadOnlyList<QaEvaluationDto>> QaEvaluations([FromQuery] int? agentUserId = null, CancellationToken ct = default)
            => _service.GetQaEvaluationsAsync(agentUserId, ct);

        [HttpPost("api/enterprise/qa"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<QaEvaluationDto> CreateQa(CreateQaEvaluationRequestDto request, CancellationToken ct)
            => _service.CreateQaEvaluationAsync(request, ct);

        // 6. Commissions Engine
        [HttpGet("api/enterprise/commissions/rules"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<IReadOnlyList<CommissionRuleDto>> CommissionRules(CancellationToken ct)
            => _service.GetCommissionRulesAsync(ct);

        [HttpPost("api/enterprise/commissions/rules"), Authorize(Policy = SecurityPolicies.AdminOnly)]
        public Task<CommissionRuleDto> CreateCommissionRule(UpsertCommissionRuleRequestDto request, CancellationToken ct)
            => _service.CreateCommissionRuleAsync(request, ct);

        [HttpDelete("api/enterprise/commissions/rules/{id:int}"), Authorize(Policy = SecurityPolicies.AdminOnly)]
        public async Task<IActionResult> DeleteCommissionRule(int id, CancellationToken ct)
        {
            await _service.DeleteCommissionRuleAsync(id, ct);
            return NoContent();
        }

        [HttpGet("api/enterprise/commissions/calculate"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public Task<IReadOnlyList<AgentCommissionSummaryDto>> CalculateCommissions([FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null, CancellationToken ct = default)
            => _service.CalculateCommissionsAsync(from, to, ct);

        // 7. Telephony Webhook (Asterisk / FreePBX / Twilio / Issabel)
        [HttpPost("api/enterprise/webhooks/telephony"), AllowAnonymous, EnableRateLimiting("PublicPolicy")]
        public async Task<IActionResult> TelephonyWebhook(TelephonyWebhookRequestDto request, CancellationToken ct)
        {
            var configuredSecret = _configuration["Webhooks:TelephonySecret"];
            if (string.IsNullOrWhiteSpace(configuredSecret))
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { code = "WEBHOOK_NOT_CONFIGURED", message = "Telephony webhook secret no configurado." });

            var providedSecret = Request.Headers["X-Webhook-Secret"].FirstOrDefault() ?? string.Empty;
            var expectedBytes = Encoding.UTF8.GetBytes(configuredSecret);
            var providedBytes = Encoding.UTF8.GetBytes(providedSecret);
            if (expectedBytes.Length != providedBytes.Length || !CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes))
                return Unauthorized(new { code = "WEBHOOK_UNAUTHORIZED", message = "Firma/secreto de webhook inválido." });

            var matched = await _service.ProcessTelephonyWebhookAsync(request, ct);
            return Ok(new { received = true, matched });
        }

        // 8. Debtor Self-Service Autopayment Portal
        [HttpPost("api/enterprise/portal/generate-link/{accountId:int}"), Authorize(Policy = SecurityPolicies.CanWorkAssignedPortfolio)]
        public Task<PortalLinkResponseDto> GeneratePortalLink(int accountId, CancellationToken ct)
            => _service.GenerateDebtorPortalLinkAsync(accountId, ct);

        [HttpGet("api/public/portal/{token}"), AllowAnonymous, EnableRateLimiting("PublicPolicy")]
        public Task<PublicDebtorPortalDto> GetPublicPortal(string token, CancellationToken ct)
            => _service.GetPublicPortalAsync(token, ct);

        [HttpPost("api/public/portal/{token}/submit-payment"), AllowAnonymous, EnableRateLimiting("PublicPolicy")]
        public async Task<IActionResult> SubmitPublicPortalPayment(string token, PublicPortalSubmitPaymentDto request, CancellationToken ct)
        {
            var receipt = await _service.SubmitPublicPortalPaymentAsync(token, request, ct);
            return Ok(new { receiptNumber = receipt, status = "Reported" });
        }
    }
}

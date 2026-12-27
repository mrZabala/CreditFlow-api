using CreditFlow.BussinesLogic.Dtos.Bpo;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Enums;
using CreditFlow.DataAccess;
using CreditFlow.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CreditFlow.Controllers
{
    [ApiController]
    public class EnterpriseBpoController : ControllerBase
    {
        private readonly IEnterpriseBpoService _service;
        private readonly IConfiguration _configuration;
        private readonly CreditFlowDbContext _context;
        public EnterpriseBpoController(IEnterpriseBpoService service, IConfiguration configuration, CreditFlowDbContext context)
        {
            _service = service;
            _configuration = configuration;
            _context = context;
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

        [HttpGet("api/enterprise/commissions/settlements"), Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public async Task<IActionResult> GetCommissionSettlements(CancellationToken ct = default)
        {
            var items = await _context.CommissionSettlements.AsNoTracking()
                .Where(s => !s.IsDeleted)
                .OrderByDescending(s => s.ClosedAt)
                .Take(50)
                .Select(s => new
                {
                    s.Id,
                    s.PeriodFrom,
                    s.PeriodTo,
                    s.Currency,
                    s.AgentCount,
                    s.TotalRecovery,
                    s.TotalCommission,
                    s.TotalCardBonus,
                    s.TotalPayout,
                    s.ClosedAt,
                    s.Notes
                })
                .ToListAsync(ct);
            return Ok(items);
        }

        [HttpPost("api/enterprise/commissions/settlements"), Authorize(Policy = SecurityPolicies.AdminOnly)]
        public async Task<IActionResult> CloseCommissionPeriod([FromBody] CloseCommissionPeriodRequest req, CancellationToken ct = default)
        {
            var tenantClaim = User.FindFirst("TenantId")?.Value;
            var userClaim = User.FindFirst("UserId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(tenantClaim, out var tenantId) || !int.TryParse(userClaim, out var userId))
                return Forbid();

            var from = req.From ?? new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var to = req.To ?? DateTime.UtcNow.Date.AddDays(1);

            var overlap = await _context.CommissionSettlements.AnyAsync(
                s => !s.IsDeleted && s.PeriodFrom < to && s.PeriodTo > from, ct);
            if (overlap)
                return Conflict(new { message = "Ya existe un cierre de comisiones que se solapa con ese período." });

            var payroll = await _service.CalculateCommissionsAsync(from, to, ct);
            var currency = payroll.FirstOrDefault()?.Currency ?? "DOP";
            var settlement = new CommissionSettlement
            {
                TenantId = tenantId,
                PeriodFrom = from,
                PeriodTo = to,
                Currency = currency,
                AgentCount = payroll.Count,
                TotalRecovery = payroll.Sum(x => x.ReconciledRecoveryAmount),
                TotalCommission = payroll.Sum(x => x.RecoveryCommissionAmount),
                TotalCardBonus = payroll.Sum(x => x.CardBonusAmount),
                TotalPayout = payroll.Sum(x => x.TotalPayout),
                ClosedByUserId = userId,
                ClosedAt = DateTime.UtcNow,
                SnapshotJson = JsonSerializer.Serialize(payroll),
                Notes = req.Notes?.Trim(),
                Active = true
            };
            _context.CommissionSettlements.Add(settlement);
            await _context.SaveChangesAsync(ct);
            return Ok(new { settlement.Id, settlement.TotalPayout, settlement.ClosedAt, settlement.AgentCount });
        }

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

        [HttpPost("api/public/portal/{token}/checkout-online"), AllowAnonymous, EnableRateLimiting("PublicPolicy")]
        public async Task<IActionResult> OnlinePortalCheckout(string token, [FromBody] PublicOnlineCheckoutRequest request, CancellationToken ct)
        {
            if (request == null || request.Amount <= 0 || string.IsNullOrWhiteSpace(request.CardLast4) || string.IsNullOrWhiteSpace(request.CardHolderName))
                return BadRequest(new { message = "Datos de pago con tarjeta incompletos." });

            _context.AllowCrossTenantOperations = true;
            var portal = await _context.DebtorPortalTokens.IgnoreQueryFilters()
                .Include(t => t.PortfolioAccount)
                .FirstOrDefaultAsync(t => t.Token == token && !t.IsDeleted, ct);
            if (portal == null) return NotFound(new { message = "Enlace de pago no encontrado." });
            if (portal.IsUsed) return StatusCode(StatusCodes.Status410Gone, new { message = "Este enlace de pago ya fue utilizado." });
            if (portal.ExpiresAt < DateTime.UtcNow) return StatusCode(StatusCodes.Status410Gone, new { message = "Este enlace de pago ha expirado." });

            var gatewayRef = $"GW-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(1000, 9999)}";
            var seq = await _context.PortfolioAccountPayments.IgnoreQueryFilters().CountAsync(p => p.TenantId == portal.TenantId, ct) + 1;
            var receipt = $"ONLINE-{DateTime.UtcNow:yyyy}-{seq:00000}";

            var acc = portal.PortfolioAccount;
            var amt = Math.Round(request.Amount, 2, MidpointRounding.AwayFromZero);

            _context.PortfolioAccountPayments.Add(new PortfolioAccountPayment
            {
                TenantId = portal.TenantId,
                PortfolioAccountId = portal.PortfolioAccountId,
                ReceiptNumber = receipt,
                PaymentDate = DateTime.UtcNow,
                Amount = amt,
                PaymentMethod = PaymentMethod.Card,
                ReferenceNumber = gatewayRef,
                Notes = $"Pago online aprobado ({request.Gateway ?? "CardGateway"}) ****{request.CardLast4.Trim()} - {request.CardHolderName.Trim()}",
                ReconciliationStatus = PaymentReconciliationStatus.Reconciled,
                ApprovedByUserId = portal.CreatedByUserId,
                ApprovedAt = DateTime.UtcNow,
                CreatedByUserId = portal.CreatedByUserId,
                Active = true
            });

            acc.PaidAmount = Math.Round(acc.PaidAmount + amt, 2, MidpointRounding.AwayFromZero);
            if (acc.PaidAmount >= acc.TotalDebt)
            {
                acc.Status = PortfolioAccountStatus.Paid;
                acc.LifecycleStatus = CaseLifecycleStatus.Completed;
            }
            portal.IsUsed = true;
            portal.UsedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(ct);
            return Ok(new { receiptNumber = receipt, gatewayReference = gatewayRef, status = "Reconciled" });
        }
    }

    public sealed class CloseCommissionPeriodRequest
    {
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public string? Notes { get; set; }
    }

    public sealed class PublicOnlineCheckoutRequest
    {
        public decimal Amount { get; set; }
        public string CardHolderName { get; set; } = string.Empty;
        public string CardLast4 { get; set; } = string.Empty;
        public string? Gateway { get; set; }
    }
}

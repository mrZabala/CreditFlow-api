using CreditFlow.BussinesLogic.Dtos.Loans;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Enums;
using CreditFlow.Common.Models;
using CreditFlow.DataAccess;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Security.Claims;
using System.Text;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/loans")]
    [Authorize(Policy = SecurityPolicies.CanViewReports)]
    public class LoansController : ControllerBase
    {
        private readonly ILoanService _loanService;
        private readonly CreditFlowDbContext _context;

        public LoansController(ILoanService loanService, CreditFlowDbContext context)
        {
            _loanService = loanService;
            _context = context;
        }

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

        [HttpPost("{id:int}/approve")]
        [Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public async Task<IActionResult> Approve(int id, CancellationToken ct)
        {
            var loan = await _context.Loans.FirstOrDefaultAsync(l => l.Id == id && !l.IsDeleted, ct);
            if (loan == null) return NotFound();
            loan.Status = LoanStatus.Approved;
            await _context.SaveChangesAsync(ct);
            return Ok(new { loan.Id, loan.LoanNumber, status = loan.Status.ToString() });
        }

        [HttpPost("{id:int}/reject")]
        [Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public async Task<IActionResult> Reject(int id, CancellationToken ct)
        {
            var loan = await _context.Loans.FirstOrDefaultAsync(l => l.Id == id && !l.IsDeleted, ct);
            if (loan == null) return NotFound();
            loan.Status = LoanStatus.Rejected;
            await _context.SaveChangesAsync(ct);
            return Ok(new { loan.Id, loan.LoanNumber, status = loan.Status.ToString() });
        }

        [HttpPost("{id:int}/disburse")]
        [Authorize(Policy = SecurityPolicies.CanApproveOperations)]
        public async Task<IActionResult> Disburse(int id, CancellationToken ct)
        {
            var loan = await _context.Loans.FirstOrDefaultAsync(l => l.Id == id && !l.IsDeleted, ct);
            if (loan == null) return NotFound();
            loan.Status = LoanStatus.Current;
            loan.DisbursementDate = DateTime.UtcNow;
            await _context.SaveChangesAsync(ct);
            return Ok(new { loan.Id, loan.LoanNumber, status = loan.Status.ToString(), loan.DisbursementDate });
        }

        [HttpPost("{id:int}/write-off")]
        [Authorize(Policy = SecurityPolicies.TenantAdminOnly)]
        public async Task<IActionResult> WriteOff(int id, CancellationToken ct)
        {
            var loan = await _context.Loans.FirstOrDefaultAsync(l => l.Id == id && !l.IsDeleted, ct);
            if (loan == null) return NotFound();
            loan.Status = LoanStatus.WrittenOff;
            await _context.SaveChangesAsync(ct);
            return Ok(new { loan.Id, loan.LoanNumber, status = loan.Status.ToString() });
        }

        [HttpGet("{id:int}/payoff-quote")]
        public async Task<IActionResult> GetPayoffQuote(int id, [FromQuery] decimal discountPercent = 0m, CancellationToken ct = default)
        {
            var loan = await _context.Loans.AsNoTracking()
                .Include(l => l.Client)
                .Include(l => l.Installments)
                .FirstOrDefaultAsync(l => l.Id == id && !l.IsDeleted, ct);
            if (loan == null) return NotFound();

            var settings = await _context.SystemSettings.AsNoTracking()
                .Where(s => !s.IsDeleted)
                .ToDictionaryAsync(s => s.Key, s => s.Value, ct);

            var validityHours = settings.TryGetValue("PayoffQuoteValidityHours", out var vh) && int.TryParse(vh, out var parsedVh) ? parsedVh : 48;
            var maxDiscount = settings.TryGetValue("CollectorMaxDiscountPercentage", out var md) && decimal.TryParse(md, out var parsedMd) ? parsedMd : 15m;
            var appliedDiscountPct = Math.Clamp(discountPercent, 0m, maxDiscount);

            var unpaidInstallments = loan.Installments.Where(i => !i.IsDeleted && i.Status != InstallmentStatus.Paid).ToList();
            var principalPending = unpaidInstallments.Sum(i => Math.Max(0m, i.PrincipalAmount - i.AmountPaid));
            var interestPending = unpaidInstallments.Sum(i => i.InterestAmount);
            var lateFeesPending = unpaidInstallments.Sum(i => i.LateFeeAmount);
            var grossPayoff = principalPending > 0 ? principalPending + interestPending + lateFeesPending : loan.RemainingBalance;
            var discountAmount = Math.Round((interestPending + lateFeesPending) * (appliedDiscountPct / 100m), 2, MidpointRounding.AwayFromZero);
            var netPayoff = Math.Max(0m, Math.Round(grossPayoff - discountAmount, 2, MidpointRounding.AwayFromZero));

            return Ok(new
            {
                loanId = loan.Id,
                loanNumber = loan.LoanNumber,
                clientName = loan.Client?.FullName ?? "Cliente",
                principalPending = Math.Round(principalPending, 2),
                interestPending = Math.Round(interestPending, 2),
                lateFeesPending = Math.Round(lateFeesPending, 2),
                grossPayoff = Math.Round(grossPayoff, 2),
                maxAllowedDiscountPercent = maxDiscount,
                appliedDiscountPercent = appliedDiscountPct,
                discountAmount,
                netPayoff,
                validUntilUtc = DateTime.UtcNow.AddHours(validityHours)
            });
        }

        [HttpGet("{id:int}/document/{type}")]
        public async Task<IActionResult> GetPrintableDocument(int id, string type, CancellationToken ct = default)
        {
            var loan = await _context.Loans.AsNoTracking()
                .Include(l => l.Client)
                .Include(l => l.LoanProduct)
                .Include(l => l.Installments)
                .FirstOrDefaultAsync(l => l.Id == id && !l.IsDeleted, ct);
            if (loan == null) return NotFound();

            var title = type.ToLowerInvariant() switch
            {
                "amortization" => "Tabla de Amortización",
                "statement" => "Estado de Cuenta",
                "payoff-letter" => "Carta de Saldo / Liquidación",
                _ => "Comprobante de Préstamo"
            };

            var rowsHtml = new StringBuilder();
            foreach (var inst in loan.Installments.Where(i => !i.IsDeleted).OrderBy(i => i.InstallmentNumber))
            {
                rowsHtml.Append($"<tr><td>#{inst.InstallmentNumber}</td><td>{inst.DueDate:yyyy-MM-dd}</td><td style='text-align:right'>{inst.PrincipalAmount:N2}</td><td style='text-align:right'>{inst.InterestAmount:N2}</td><td style='text-align:right'>{inst.LateFeeAmount:N2}</td><td style='text-align:right'>{inst.TotalDue:N2}</td><td>{inst.Status}</td></tr>");
            }

            var html = $@"<!DOCTYPE html>
<html lang='es'><head><meta charset='utf-8'/><title>{WebUtility.HtmlEncode(title)} - {WebUtility.HtmlEncode(loan.LoanNumber)}</title>
<style>body{{font-family:Arial,sans-serif;padding:32px;color:#0f172a}}h1{{margin:0 0 8px;color:#092B59}}table{{width:100%;border-collapse:collapse;margin-top:20px;font-size:12px}}th,td{{border:1px solid #cbd5e1;padding:6px 8px}}th{{background:#f1f5f9;text-align:left}}.meta{{display:grid;grid-template-columns:1fr 1fr;gap:8px;margin-top:16px;font-size:13px}}@media print{{.no-print{{display:none}}}}</style></head>
<body>
<div class='no-print' style='margin-bottom:16px'><button onclick='window.print()' style='padding:8px 16px;background:#2583EB;color:#fff;border:none;border-radius:6px;cursor:pointer'>Imprimir / Guardar PDF</button></div>
<h1>CreditFlow — {WebUtility.HtmlEncode(title)}</h1>
<p>Generado: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC</p>
<div class='meta'>
  <div><strong>Préstamo:</strong> {WebUtility.HtmlEncode(loan.LoanNumber)}</div>
  <div><strong>Cliente:</strong> {WebUtility.HtmlEncode(loan.Client?.FullName ?? "")} ({WebUtility.HtmlEncode(loan.Client?.DocumentNumber ?? "")})</div>
  <div><strong>Capital Original:</strong> {loan.PrincipalAmount:N2}</div>
  <div><strong>Balance Pendiente:</strong> {loan.RemainingBalance:N2}</div>
  <div><strong>Tasa:</strong> {loan.InterestRate:N2}% | <strong>Plazo:</strong> {loan.TermMonths} meses</div>
  <div><strong>Estado:</strong> {loan.Status}</div>
</div>
<table><thead><tr><th>Cuota</th><th>Vencimiento</th><th>Capital</th><th>Interés</th><th>Mora</th><th>Total</th><th>Estado</th></tr></thead><tbody>{rowsHtml}</tbody></table>
</body></html>";

            return Content(html, "text/html; charset=utf-8");
        }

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

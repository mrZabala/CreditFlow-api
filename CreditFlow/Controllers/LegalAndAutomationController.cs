using CreditFlow.Common.Constants;
using CreditFlow.Common.Enums;
using CreditFlow.DataAccess;
using CreditFlow.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Authorize(Policy = SecurityPolicies.CanApproveOperations)]
    public class LegalAndAutomationController : ControllerBase
    {
        private readonly CreditFlowDbContext _context;

        public LegalAndAutomationController(CreditFlowDbContext context) => _context = context;

        private int RequireTenantId()
        {
            var claim = User.FindFirst("TenantId")?.Value;
            if (!int.TryParse(claim, out var tid) || tid <= 0)
                throw new UnauthorizedAccessException("TenantId requerido.");
            return tid;
        }

        // ==================== MÓDULO LEGAL / COBRANZA JUDICIAL ====================

        [HttpGet("api/legal/candidates")]
        public async Task<IActionResult> GetLegalCandidates([FromQuery] int minDaysPastDue = 120, CancellationToken ct = default)
        {
            var existingAccountIds = await _context.LegalCases.AsNoTracking()
                .Where(c => !c.IsDeleted && c.Stage != "Closed")
                .Select(c => c.PortfolioAccountId)
                .ToListAsync(ct);

            var candidates = await _context.PortfolioAccounts.AsNoTracking()
                .Include(a => a.PortfolioBatch)
                .Where(a => !a.IsDeleted
                    && a.DaysPastDue >= minDaysPastDue
                    && a.Status != PortfolioAccountStatus.Paid
                    && !existingAccountIds.Contains(a.Id))
                .OrderByDescending(a => a.DaysPastDue)
                .Take(100)
                .Select(a => new
                {
                    a.Id,
                    a.ClientId,
                    a.ExternalAccountNumber,
                    a.DebtorName,
                    DebtorDocument = a.DocumentNumber,
                    a.DaysPastDue,
                    a.TotalDebt,
                    a.PaidAmount,
                    RemainingBalance = a.TotalDebt - a.PaidAmount,
                    BankName = a.PortfolioBatch.SourceEntity,
                    Currency = a.PortfolioBatch.Currency
                })
                .ToListAsync(ct);

            return Ok(candidates);
        }

        [HttpGet("api/legal/cases")]
        public async Task<IActionResult> GetLegalCases([FromQuery] string? stage = null, CancellationToken ct = default)
        {
            var q = _context.LegalCases.AsNoTracking()
                .Include(c => c.PortfolioAccount)
                .Include(c => c.Client)
                .Where(c => !c.IsDeleted);

            if (!string.IsNullOrWhiteSpace(stage))
                q = q.Where(c => c.Stage == stage.Trim());

            var items = await q.OrderByDescending(c => c.OpenedAt)
                .Select(c => new
                {
                    c.Id,
                    c.PortfolioAccountId,
                    c.ClientId,
                    AccountNumber = c.PortfolioAccount.ExternalAccountNumber,
                    DebtorName = c.PortfolioAccount.DebtorName,
                    DaysPastDue = c.PortfolioAccount.DaysPastDue,
                    c.CaseNumber,
                    c.AssignedLawyer,
                    c.CourtName,
                    c.Stage,
                    c.ClaimedAmount,
                    c.LegalFees,
                    c.OpenedAt,
                    c.NextHearingAt,
                    c.Notes
                })
                .ToListAsync(ct);

            return Ok(items);
        }

        [HttpPost("api/legal/cases")]
        public async Task<IActionResult> CreateLegalCase([FromBody] CreateLegalCaseRequest req, CancellationToken ct = default)
        {
            if (req == null || req.PortfolioAccountId <= 0 || string.IsNullOrWhiteSpace(req.AssignedLawyer))
                return BadRequest(new { message = "Cuenta y abogado asignado son requeridos." });

            var tenantId = RequireTenantId();
            var account = await _context.PortfolioAccounts
                .FirstOrDefaultAsync(a => a.Id == req.PortfolioAccountId && !a.IsDeleted, ct);
            if (account == null) return NotFound(new { message = "Cuenta de cartera no encontrada." });

            var count = await _context.LegalCases.CountAsync(ct) + 1;
            var legalCase = new LegalCase
            {
                TenantId = tenantId,
                PortfolioAccountId = account.Id,
                ClientId = account.ClientId ?? 0,
                CaseNumber = string.IsNullOrWhiteSpace(req.CaseNumber)
                    ? $"EXP-{DateTime.UtcNow:yyyy}-{count:0000}"
                    : req.CaseNumber.Trim(),
                AssignedLawyer = req.AssignedLawyer.Trim(),
                CourtName = req.CourtName?.Trim(),
                Stage = string.IsNullOrWhiteSpace(req.Stage) ? "Notice" : req.Stage.Trim(),
                ClaimedAmount = req.ClaimedAmount > 0 ? req.ClaimedAmount : Math.Max(0m, account.TotalDebt - account.PaidAmount),
                LegalFees = Math.Max(0m, req.LegalFees),
                OpenedAt = DateTime.UtcNow,
                NextHearingAt = req.NextHearingAt,
                Notes = req.Notes?.Trim(),
                Active = true
            };

            _context.LegalCases.Add(legalCase);
            _context.PortfolioAuditLogs.Add(new PortfolioAuditLog
            {
                TenantId = tenantId,
                PortfolioAccountId = account.Id,
                EntityType = "LegalCase",
                ActionType = "EscalatedToLegal",
                NewValue = $"{legalCase.CaseNumber} ({legalCase.AssignedLawyer})",
                Reason = req.Notes ?? "Escalado a cobranza judicial",
                PerformedBy = User.FindFirstValue(ClaimTypes.Name) ?? "system",
                PerformedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync(ct);
            return Ok(new { legalCase.Id, legalCase.CaseNumber, legalCase.Stage });
        }

        [HttpPatch("api/legal/cases/{id:int}/stage")]
        public async Task<IActionResult> UpdateLegalStage(int id, [FromBody] UpdateLegalStageRequest req, CancellationToken ct = default)
        {
            var legalCase = await _context.LegalCases.FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted, ct);
            if (legalCase == null) return NotFound();

            if (!string.IsNullOrWhiteSpace(req.Stage)) legalCase.Stage = req.Stage.Trim();
            if (!string.IsNullOrWhiteSpace(req.AssignedLawyer)) legalCase.AssignedLawyer = req.AssignedLawyer.Trim();
            if (req.CourtName != null) legalCase.CourtName = req.CourtName.Trim();
            if (req.LegalFees.HasValue && req.LegalFees.Value >= 0) legalCase.LegalFees = req.LegalFees.Value;
            if (req.NextHearingAt.HasValue) legalCase.NextHearingAt = req.NextHearingAt.Value;
            if (req.Notes != null) legalCase.Notes = req.Notes.Trim();

            await _context.SaveChangesAsync(ct);
            return Ok(new { legalCase.Id, legalCase.Stage, legalCase.LegalFees, legalCase.NextHearingAt });
        }

        // ==================== REGLAS AUTOMÁTICAS DE REASIGNACIÓN ====================

        [HttpGet("api/automation/rules")]
        public async Task<IActionResult> GetRules(CancellationToken ct = default)
        {
            var rules = await _context.ReassignmentRules.AsNoTracking()
                .Where(r => !r.IsDeleted)
                .OrderByDescending(r => r.CreationDate)
                .Select(r => new
                {
                    r.Id,
                    r.Name,
                    r.StaleDaysThreshold,
                    r.BrokenPromisesThreshold,
                    r.ActionType,
                    r.IsEnabled,
                    r.Notes
                })
                .ToListAsync(ct);
            return Ok(rules);
        }

        [HttpPost("api/automation/rules")]
        public async Task<IActionResult> CreateRule([FromBody] UpsertReassignmentRuleRequest req, CancellationToken ct = default)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Name))
                return BadRequest(new { message = "El nombre de la regla es obligatorio." });

            var tenantId = RequireTenantId();
            var rule = new ReassignmentRule
            {
                TenantId = tenantId,
                Name = req.Name.Trim(),
                StaleDaysThreshold = Math.Max(1, req.StaleDaysThreshold),
                BrokenPromisesThreshold = Math.Max(1, req.BrokenPromisesThreshold),
                ActionType = string.IsNullOrWhiteSpace(req.ActionType) ? "ReassignCollector" : req.ActionType.Trim(),
                IsEnabled = req.IsEnabled,
                Notes = req.Notes?.Trim(),
                Active = true
            };
            _context.ReassignmentRules.Add(rule);
            await _context.SaveChangesAsync(ct);
            return Ok(new { rule.Id, rule.Name, rule.ActionType, rule.IsEnabled });
        }

        [HttpDelete("api/automation/rules/{id:int}")]
        public async Task<IActionResult> DeleteRule(int id, CancellationToken ct = default)
        {
            var rule = await _context.ReassignmentRules.FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, ct);
            if (rule == null) return NotFound();
            rule.IsDeleted = true;
            rule.Active = false;
            await _context.SaveChangesAsync(ct);
            return NoContent();
        }

        [HttpPost("api/automation/rules/run-now")]
        public async Task<IActionResult> RunRulesNow(CancellationToken ct = default)
        {
            var tenantId = RequireTenantId();
            var rules = await _context.ReassignmentRules
                .Where(r => !r.IsDeleted && r.IsEnabled)
                .ToListAsync(ct);

            if (rules.Count == 0)
                return Ok(new { affectedAccounts = 0, message = "No hay reglas activas." });

            var collectors = await _context.Users.AsNoTracking()
                .Include(u => u.Role)
                .Where(u => u.TenantId == tenantId && u.Active && !u.IsDeleted && u.Role.Name == AppRoles.Collector)
                .OrderBy(u => u.Id)
                .Select(u => u.Id)
                .ToListAsync(ct);

            var now = DateTime.UtcNow;
            var openAccounts = await _context.PortfolioAccounts
                .Where(a => !a.IsDeleted && a.Status != PortfolioAccountStatus.Paid)
                .ToListAsync(ct);

            var brokenPromiseCounts = await _context.PortfolioAccountActions.AsNoTracking()
                .Where(act => !act.IsDeleted && act.PromiseDate != null && act.PromiseDate < now)
                .GroupBy(act => act.PortfolioAccountId)
                .Select(g => new { AccountId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.AccountId, x => x.Count, ct);

            int affected = 0;
            int rrIdx = 0;
            foreach (var rule in rules)
            {
                var staleCutoff = now.AddDays(-rule.StaleDaysThreshold);
                foreach (var acc in openAccounts)
                {
                    var lastTouch = acc.LastActionDate ?? acc.AssignedAt ?? acc.CreationDate;
                    var isStale = lastTouch <= staleCutoff;
                    var brokenCount = brokenPromiseCounts.TryGetValue(acc.Id, out var bc) ? bc : 0;
                    if (!isStale && brokenCount < rule.BrokenPromisesThreshold) continue;

                    if (rule.ActionType == "ReassignCollector" && collectors.Count > 1)
                    {
                        var nextCollector = collectors.FirstOrDefault(id => id != acc.AssignedCollectorId);
                        if (nextCollector > 0)
                        {
                            var idx = (rrIdx++) % collectors.Count;
                            nextCollector = collectors[idx] == acc.AssignedCollectorId
                                ? collectors[(idx + 1) % collectors.Count]
                                : collectors[idx];
                            acc.AssignedCollectorId = nextCollector;
                            acc.AssignedAt = now;
                            affected++;
                        }
                    }
                    else if (rule.ActionType == "EscalateSupervisor")
                    {
                        acc.EscalatedAt = now;
                        affected++;
                    }
                    else if (rule.ActionType == "EscalateLegal" && acc.DaysPastDue >= 120)
                    {
                        var hasLegal = await _context.LegalCases.AnyAsync(l => l.PortfolioAccountId == acc.Id && !l.IsDeleted, ct);
                        if (!hasLegal)
                        {
                            _context.LegalCases.Add(new LegalCase
                            {
                                TenantId = tenantId,
                                PortfolioAccountId = acc.Id,
                                ClientId = acc.ClientId ?? 0,
                                CaseNumber = $"AUTO-{now:yyyyMMdd}-{acc.Id}",
                                AssignedLawyer = "Pendiente de asignar",
                                Stage = "Notice",
                                ClaimedAmount = Math.Max(0m, acc.TotalDebt - acc.PaidAmount),
                                OpenedAt = now,
                                Notes = $"Escalado automáticamente por regla '{rule.Name}'",
                                Active = true
                            });
                            acc.EscalatedAt = now;
                            affected++;
                        }
                    }
                }
            }

            await _context.SaveChangesAsync(ct);
            return Ok(new { affectedAccounts = affected, rulesEvaluated = rules.Count });
        }
    }

    public sealed class CreateLegalCaseRequest
    {
        public int PortfolioAccountId { get; set; }
        public string? CaseNumber { get; set; }
        public string AssignedLawyer { get; set; } = string.Empty;
        public string? CourtName { get; set; }
        public string? Stage { get; set; }
        public decimal ClaimedAmount { get; set; }
        public decimal LegalFees { get; set; }
        public DateTime? NextHearingAt { get; set; }
        public string? Notes { get; set; }
    }

    public sealed class UpdateLegalStageRequest
    {
        public string? Stage { get; set; }
        public string? AssignedLawyer { get; set; }
        public string? CourtName { get; set; }
        public decimal? LegalFees { get; set; }
        public DateTime? NextHearingAt { get; set; }
        public string? Notes { get; set; }
    }

    public sealed class UpsertReassignmentRuleRequest
    {
        public string Name { get; set; } = string.Empty;
        public int StaleDaysThreshold { get; set; } = 7;
        public int BrokenPromisesThreshold { get; set; } = 2;
        public string ActionType { get; set; } = "ReassignCollector";
        public bool IsEnabled { get; set; } = true;
        public string? Notes { get; set; }
    }
}

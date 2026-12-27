using CreditFlow.BussinesLogic.Dtos.Bpo;
using CreditFlow.BussinesLogic.Dtos.Reports;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Enums;
using CreditFlow.DataAccess;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/reports")]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly IReportService _reportService;
        private readonly IBpoCrmService _bpoService;
        private readonly CreditFlowDbContext _context;

        public ReportsController(IReportService reportService, IBpoCrmService bpoService, CreditFlowDbContext context)
        {
            _reportService = reportService;
            _bpoService = bpoService;
            _context = context;
        }

        [HttpGet("bpo-kpis")]
        [Authorize(Policy = SecurityPolicies.CanViewReports)]
        public Task<BpoKpiReportDto> BpoKpis([FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null, CancellationToken cancellationToken = default)
            => _bpoService.GetBpoKpiReportAsync(from, to, cancellationToken);

        [HttpGet("portfolio-summary")]
        [Authorize(Policy = SecurityPolicies.CanManageCredits)]
        public Task<PortfolioSummaryDto> PortfolioSummary(CancellationToken cancellationToken)
            => _reportService.GetPortfolioSummaryAsync(cancellationToken);

        [HttpGet("aging")]
        [Authorize(Policy = SecurityPolicies.CanManageCredits)]
        public Task<IReadOnlyList<AgingBucketDto>> Aging(CancellationToken cancellationToken)
            => _reportService.GetAgingAsync(cancellationToken);

        [HttpGet("collector-performance")]
        [Authorize(Policy = SecurityPolicies.CanViewReports)]
        public Task<IReadOnlyList<CollectorPerformanceDto>> CollectorPerformance(CancellationToken cancellationToken)
            => _reportService.GetCollectorPerformanceAsync(cancellationToken);

        [HttpGet("export/agent-productivity")]
        [Authorize(Policy = SecurityPolicies.CanExportReports)]
        public async Task<IActionResult> ExportAgentProductivity([FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null, CancellationToken cancellationToken = default)
        {
            if (!TryGetTenantId(out var tenantId)) return Forbid();
            var start = from ?? DateTime.UtcNow.Date.AddDays(-30);
            var end = (to ?? DateTime.UtcNow.Date).AddDays(1);

            var agents = await _context.Users.AsNoTracking()
                .Include(u => u.Role)
                .Where(u => u.TenantId == tenantId && !u.IsDeleted && u.Active &&
                    (u.Role.Name == AppRoles.Collector || u.Role.Name == AppRoles.Supervisor))
                .OrderBy(u => u.FullName)
                .ToListAsync(cancellationToken);

            var actions = await _context.PortfolioAccountActions.AsNoTracking()
                .Where(a => a.TenantId == tenantId && !a.IsDeleted && a.ActionDate >= start && a.ActionDate < end)
                .ToListAsync(cancellationToken);

            var payments = await _context.PortfolioAccountPayments.AsNoTracking()
                .Where(p => p.TenantId == tenantId && !p.IsDeleted && p.ReconciliationStatus == PaymentReconciliationStatus.Reconciled && p.PaymentDate >= start && p.PaymentDate < end)
                .ToListAsync(cancellationToken);

            var sb = new StringBuilder();
            sb.AppendLine("Agente,Usuario,Rol,Gestiones,Contactos Efectivos,Promesas Registradas,Pagos Conciliados,Monto Recuperado");
            foreach (var ag in agents)
            {
                var agActions = actions.Where(a => a.CreatedByUserId == ag.Id).ToList();
                var effective = agActions.Count(a => a.Outcome != CollectionOutcome.NoContact);
                var promises = agActions.Count(a => a.Outcome == CollectionOutcome.PromiseToPay || a.PromiseDate.HasValue);
                var agPayments = payments.Where(p => p.CreatedByUserId == ag.Id).ToList();
                var recovered = agPayments.Sum(p => p.Amount);
                var roleLabel = ag.Role.Name == AppRoles.Supervisor ? "Supervisor" : "Agente";
                sb.AppendLine($"{Csv(ag.FullName)},{Csv(ag.Username)},{Csv(roleLabel)},{agActions.Count},{effective},{promises},{agPayments.Count},{recovered:F2}");
            }

            return CsvFile(sb.ToString(), $"productividad-agentes-{DateTime.UtcNow:yyyy-MM-dd}.csv");
        }

        [HttpGet("export/recovery-by-entity")]
        [Authorize(Policy = SecurityPolicies.CanExportReports)]
        public async Task<IActionResult> ExportRecoveryByEntity(CancellationToken cancellationToken = default)
        {
            if (!TryGetTenantId(out var tenantId)) return Forbid();

            var rows = await _context.PortfolioAccounts.AsNoTracking()
                .Include(a => a.PortfolioBatch)
                .Where(a => a.TenantId == tenantId && !a.IsDeleted)
                .GroupBy(a => new { a.PortfolioBatch.SourceEntity, a.PortfolioBatch.Currency })
                .Select(g => new
                {
                    g.Key.SourceEntity,
                    g.Key.Currency,
                    TotalAccounts = g.Count(),
                    OverdueAccounts = g.Count(x => x.DaysPastDue > 0 && x.Status != PortfolioAccountStatus.Paid),
                    TotalDebt = g.Sum(x => x.TotalDebt),
                    PaidAmount = g.Sum(x => x.PaidAmount)
                })
                .OrderByDescending(x => x.TotalDebt)
                .ToListAsync(cancellationToken);

            var sb = new StringBuilder();
            sb.AppendLine("Banco o Entidad,Moneda,Total Cuentas,Cuentas Vencidas,Deuda Total,Recuperado,Saldo Pendiente,Porcentaje Recuperacion");
            foreach (var r in rows)
            {
                var pending = Math.Max(0m, r.TotalDebt - r.PaidAmount);
                var pct = r.TotalDebt > 0 ? Math.Round(r.PaidAmount / r.TotalDebt * 100m, 2) : 0m;
                sb.AppendLine($"{Csv(r.SourceEntity)},{Csv(r.Currency)},{r.TotalAccounts},{r.OverdueAccounts},{r.TotalDebt:F2},{r.PaidAmount:F2},{pending:F2},{pct:F2}%");
            }

            return CsvFile(sb.ToString(), $"cartera-por-banco-{DateTime.UtcNow:yyyy-MM-dd}.csv");
        }

        [HttpGet("export/broken-promises")]
        [Authorize(Policy = SecurityPolicies.CanExportReports)]
        public async Task<IActionResult> ExportBrokenPromises(CancellationToken cancellationToken = default)
        {
            if (!TryGetTenantId(out var tenantId)) return Forbid();
            var today = DateTime.UtcNow.Date;

            var items = await _context.PortfolioAccounts.AsNoTracking()
                .Include(a => a.PortfolioBatch)
                .Include(a => a.AssignedCollector)
                .Where(a => a.TenantId == tenantId
                    && !a.IsDeleted
                    && a.Status != PortfolioAccountStatus.Paid
                    && a.NextPromiseDate.HasValue
                    && a.NextPromiseDate.Value < today)
                .OrderBy(a => a.NextPromiseDate)
                .ToListAsync(cancellationToken);

            var sb = new StringBuilder();
            sb.AppendLine("Cliente,Documento,Telefono,Banco o Entidad,Cuenta,Fecha Promesa,Monto Prometido,Saldo Pendiente,Dias Atraso,Agente Asignado");
            foreach (var a in items)
            {
                var pending = Math.Max(0m, a.TotalDebt - a.PaidAmount);
                sb.AppendLine(
                    $"{Csv(a.DebtorName)},{Csv(a.DocumentNumber)},{Csv(a.Phone)},{Csv(a.PortfolioBatch.SourceEntity)},{Csv(a.ExternalAccountNumber)}," +
                    $"{a.NextPromiseDate:yyyy-MM-dd},{(a.NextPromiseAmount ?? 0m):F2},{pending:F2},{a.DaysPastDue},{Csv(a.AssignedCollector?.FullName ?? "Sin asignar")}");
            }

            return CsvFile(sb.ToString(), $"promesas-incumplidas-{DateTime.UtcNow:yyyy-MM-dd}.csv");
        }

        private bool TryGetTenantId(out int tenantId)
        {
            var raw = User.FindFirst("tenant_id")?.Value ?? User.FindFirst("TenantId")?.Value;
            return int.TryParse(raw, out tenantId) && tenantId > 0;
        }

        private static string Csv(string? value)
        {
            var v = (value ?? string.Empty).Replace("\"", "\"\"");
            return $"\"{v}\"";
        }

        private FileContentResult CsvFile(string content, string fileName)
        {
            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(content)).ToArray();
            return File(bytes, "text/csv; charset=utf-8", fileName);
        }
    }
}

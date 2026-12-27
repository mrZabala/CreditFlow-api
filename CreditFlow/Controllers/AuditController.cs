using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Services;
using CreditFlow.DataAccess;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/audit")]
    [Authorize(Policy = SecurityPolicies.CanViewAuditLogs)]
    public class AuditController : ControllerBase
    {
        private readonly CreditFlowDbContext _context;
        private readonly ICurrentUserService _currentUser;
        private readonly IAuditService _auditService;

        public AuditController(
            CreditFlowDbContext context,
            ICurrentUserService currentUser,
            IAuditService auditService)
        {
            _context = context;
            _currentUser = currentUser;
            _auditService = auditService;
        }

        private int RequireTenantId() =>
            _currentUser.TenantId is > 0
                ? _currentUser.TenantId.Value
                : throw new CreditFlow.Common.Exceptions.BusinessException("TENANT_REQUIRED", "Contexto de empresa (Tenant) obligatorio.", System.Net.HttpStatusCode.Forbidden);

        [HttpGet]
        public async Task<IActionResult> GetPaged(
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            [FromQuery] string? module = null,
            [FromQuery] string? action = null,
            [FromQuery] string? role = null,
            [FromQuery] string? entityType = null,
            [FromQuery] string? entityId = null,
            [FromQuery] string? search = null,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 25,
            CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenantId();
            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = BuildFilteredQuery(tenantId, from, to, module, action, role, entityType, entityId, search);
            var totalCount = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderByDescending(x => x.CreatedAtUtc)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new
                {
                    x.Id,
                    x.UserId,
                    x.UserName,
                    x.UserRole,
                    x.Module,
                    x.Action,
                    x.EntityType,
                    x.EntityId,
                    x.Summary,
                    x.OldValuesJson,
                    x.NewValuesJson,
                    x.IpAddress,
                    x.CreatedAtUtc
                })
                .ToListAsync(cancellationToken);

            return Ok(new { items, pageNumber, pageSize, totalCount });
        }

        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary(CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenantId();
            var since = DateTime.UtcNow.AddDays(-30);

            var logs = await _context.CrmAuditLogs.AsNoTracking()
                .Where(x => x.TenantId == tenantId && x.CreatedAtUtc >= since)
                .Select(x => new { x.Module, x.UserRole, x.UserName, x.Action })
                .ToListAsync(cancellationToken);

            return Ok(new
            {
                totalLast30Days = logs.Count,
                byModule = logs.GroupBy(x => x.Module).Select(g => new { module = g.Key, count = g.Count() }).OrderByDescending(x => x.count),
                byRole = logs.GroupBy(x => x.UserRole).Select(g => new { role = g.Key, count = g.Count() }).OrderByDescending(x => x.count),
                topActors = logs.GroupBy(x => x.UserName).Select(g => new { userName = g.Key, count = g.Count() }).OrderByDescending(x => x.count).Take(10)
            });
        }

        [HttpGet("entity/{entityType}/{entityId}")]
        public async Task<IActionResult> GetEntityTimeline(string entityType, string entityId, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenantId();
            var items = await _context.CrmAuditLogs.AsNoTracking()
                .Where(x => x.TenantId == tenantId && x.EntityType == entityType && x.EntityId == entityId)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Take(100)
                .Select(x => new
                {
                    x.Id,
                    x.UserName,
                    x.UserRole,
                    x.Module,
                    x.Action,
                    x.Summary,
                    x.OldValuesJson,
                    x.NewValuesJson,
                    x.IpAddress,
                    x.CreatedAtUtc
                })
                .ToListAsync(cancellationToken);

            return Ok(items);
        }

        [HttpGet("export")]
        [Authorize(Policy = SecurityPolicies.CanExportReports)]
        public async Task<IActionResult> ExportCsv(
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            [FromQuery] string? module = null,
            [FromQuery] string? action = null,
            [FromQuery] string? role = null,
            [FromQuery] string? search = null,
            CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenantId();
            var rows = await BuildFilteredQuery(tenantId, from, to, module, action, role, null, null, search)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Take(5000)
                .ToListAsync(cancellationToken);

            await _auditService.LogAsync(
                "Auditoria",
                "ExportCsv",
                "AuditLog",
                "export",
                $"Exportó {rows.Count} registros de auditoría a CSV.",
                newValues: new { count = rows.Count, from, to, module, action, role, search },
                cancellationToken: cancellationToken);

            var sb = new StringBuilder();
            sb.AppendLine("FechaUTC,Usuario,Rol,Modulo,Accion,Entidad,EntidadId,Resumen,IP");
            static string Esc(string? s) => $"\"{(s ?? string.Empty).Replace("\"", "\"\"")}\"";
            foreach (var r in rows)
            {
                sb.AppendLine(string.Join(",",
                    Esc(r.CreatedAtUtc.ToString("yyyy-MM-dd HH:mm:ss")),
                    Esc(r.UserName),
                    Esc(r.UserRole),
                    Esc(r.Module),
                    Esc(r.Action),
                    Esc(r.EntityType),
                    Esc(r.EntityId),
                    Esc(r.Summary),
                    Esc(r.IpAddress)));
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "text/csv; charset=utf-8", $"auditoria_creditflow_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv");
        }

        private IQueryable<CreditFlow.Domain.Entities.CrmAuditLog> BuildFilteredQuery(
            int tenantId,
            DateTime? from,
            DateTime? to,
            string? module,
            string? action,
            string? role,
            string? entityType,
            string? entityId,
            string? search)
        {
            var query = _context.CrmAuditLogs.AsNoTracking().Where(x => x.TenantId == tenantId);
            if (from.HasValue) query = query.Where(x => x.CreatedAtUtc >= from.Value);
            if (to.HasValue) query = query.Where(x => x.CreatedAtUtc <= to.Value.Date.AddDays(1).AddTicks(-1));
            if (!string.IsNullOrWhiteSpace(module)) query = query.Where(x => x.Module == module);
            if (!string.IsNullOrWhiteSpace(action)) query = query.Where(x => x.Action.Contains(action));
            if (!string.IsNullOrWhiteSpace(role)) query = query.Where(x => x.UserRole == role);
            if (!string.IsNullOrWhiteSpace(entityType)) query = query.Where(x => x.EntityType == entityType);
            if (!string.IsNullOrWhiteSpace(entityId)) query = query.Where(x => x.EntityId == entityId);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(x =>
                    x.Summary.Contains(term) ||
                    x.UserName.Contains(term) ||
                    x.EntityId.Contains(term) ||
                    x.Action.Contains(term));
            }
            return query;
        }
    }
}

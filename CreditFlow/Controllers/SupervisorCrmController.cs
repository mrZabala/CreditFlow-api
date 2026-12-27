using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using ClosedXML.Excel;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Enums;
using CreditFlow.Common.Services;
using CreditFlow.DataAccess;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/supervisor")]
    [Authorize]
    public class SupervisorCrmController : ControllerBase
    {
        private readonly CreditFlowDbContext _context;
        private readonly ICurrentUserService _currentUser;
        private readonly IAuditService _auditService;

        public SupervisorCrmController(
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

        // =========================================================================
        // 1. DRY-RUN VALIDATION & RECONCILIATION COUNT BEFORE IMPORTING DATA
        // =========================================================================
        [HttpPost("portfolios/validate-upload")]
        [Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public async Task<IActionResult> ValidateUpload(IFormFile file, CancellationToken cancellationToken = default)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Selecciona un archivo Excel (.xlsx) o CSV para validar." });

            var tenantId = RequireTenantId();
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (ext is not (".csv" or ".xlsx" or ".xls"))
                return BadRequest(new { message = "Formato no soportado. Usa .xlsx o .csv." });

            byte[] fileBytes;
            using (var ms = new MemoryStream())
            {
                await file.CopyToAsync(ms, cancellationToken);
                fileBytes = ms.ToArray();
            }

            var sha256 = Convert.ToHexString(SHA256.HashData(fileBytes)).ToLowerInvariant();
            var rows = ParseTabularRows(fileBytes, ext);

            var existingAccountNumbers = await _context.PortfolioAccounts.AsNoTracking()
                .Where(a => a.TenantId == tenantId && !a.IsDeleted)
                .Select(a => a.ExternalAccountNumber)
                .ToListAsync(cancellationToken);
            var existingSet = new HashSet<string>(existingAccountNumbers.Where(x => !string.IsNullOrWhiteSpace(x)), StringComparer.OrdinalIgnoreCase);
            var seenInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            int validNew = 0, validUpdate = 0, duplicateInFile = 0, invalidCount = 0;
            decimal totalCapital = 0m, totalLateFee = 0m, totalDebt = 0m;
            var dpdBuckets = new Dictionary<string, (int Count, decimal Amount)>
            {
                ["0-30"] = (0, 0m),
                ["31-60"] = (0, 0m),
                ["61-90"] = (0, 0m),
                ["91-120"] = (0, 0m),
                [">120"] = (0, 0m)
            };
            var errors = new List<object>();

            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var rowNum = i + 2; // Header is row 1
                var doc = Pick(row, "documentnumber", "cedula", "documento", "rnc", "identificacion", "dni");
                var name = Pick(row, "debtorname", "nombre", "cliente", "titular", "fullname", "deudor");
                var account = Pick(row, "externalaccountnumber", "cuenta", "account", "prestamo", "loan", "contrato", "numerocuenta");
                var phone = Pick(row, "phone", "telefono", "celular", "movil", "tel");
                var debtRaw = Pick(row, "totaldebt", "deuda", "saldo", "balance", "monto", "montototal");
                var capRaw = Pick(row, "principalbalance", "capital", "principal");
                var lateRaw = Pick(row, "latefeebalance", "mora", "cargos");
                var dpdRaw = Pick(row, "dayspastdue", "dpd", "diasmora", "diasdemora", "atraso");

                var rowErrors = new List<string>();
                if (string.IsNullOrWhiteSpace(name)) rowErrors.Add("Falta nombre del deudor");
                if (string.IsNullOrWhiteSpace(doc) && string.IsNullOrWhiteSpace(account))
                    rowErrors.Add("Falta cédula/documento y número de cuenta");
                if (!TryParseDecimal(debtRaw, out var debtVal) || debtVal <= 0)
                    rowErrors.Add($"Saldo/deuda inválido ('{debtRaw}')");
                if (!string.IsNullOrWhiteSpace(phone) && phone.Count(char.IsDigit) < 7)
                    rowErrors.Add($"Teléfono incompleto ('{phone}')");

                if (rowErrors.Count > 0)
                {
                    invalidCount++;
                    errors.Add(new
                    {
                        rowNumber = rowNum,
                        documentNumber = doc,
                        accountNumber = account,
                        debtorName = name,
                        reason = string.Join("; ", rowErrors)
                    });
                    continue;
                }

                var key = !string.IsNullOrWhiteSpace(account) ? account.Trim() : $"DOC-{doc.Trim()}";
                if (!seenInFile.Add(key))
                {
                    duplicateInFile++;
                    errors.Add(new
                    {
                        rowNumber = rowNum,
                        documentNumber = doc,
                        accountNumber = account,
                        debtorName = name,
                        reason = "Registro duplicado dentro del mismo archivo"
                    });
                    continue;
                }

                if (existingSet.Contains(key)) validUpdate++;
                else validNew++;

                TryParseDecimal(capRaw, out var capVal);
                TryParseDecimal(lateRaw, out var lateVal);
                int.TryParse(new string((dpdRaw ?? "0").Where(c => char.IsDigit(c) || c == '-').ToArray()), out var dpd);
                dpd = Math.Max(0, dpd);

                totalDebt += debtVal;
                totalCapital += capVal > 0 ? capVal : debtVal;
                totalLateFee += lateVal > 0 ? lateVal : 0m;

                var bucketKey = GetDpdBucket(dpd);
                var cur = dpdBuckets[bucketKey];
                dpdBuckets[bucketKey] = (cur.Count + 1, cur.Amount + debtVal);
            }

            var totalRows = rows.Count;
            var mathCheckPassed = totalRows == (validNew + validUpdate + duplicateInFile + invalidCount);

            await _auditService.LogAsync(
                "Carteras",
                "ValidateUpload",
                "PortfolioUpload",
                sha256[..12],
                $"Validación de archivo '{file.FileName}': {totalRows} filas ({validNew} nuevas, {validUpdate} actualizaciones, {duplicateInFile} duplicadas, {invalidCount} errores).",
                newValues: new { fileName = file.FileName, sha256, totalRows, validNew, validUpdate, duplicateInFile, invalidCount, totalDebt },
                cancellationToken: cancellationToken);

            return Ok(new
            {
                fileName = file.FileName,
                fileSizeBytes = file.Length,
                fileHashSha256 = sha256,
                totalRows,
                validNewCount = validNew,
                validUpdateCount = validUpdate,
                duplicateInFileCount = duplicateInFile,
                invalidCount,
                mathCheckPassed,
                totalCapital = Math.Round(totalCapital, 2),
                totalLateFee = Math.Round(totalLateFee, 2),
                totalDebtAmount = Math.Round(totalDebt, 2),
                dpdBuckets = dpdBuckets.Select(kv => new { bucket = kv.Key, count = kv.Value.Count, amount = Math.Round(kv.Value.Amount, 2) }),
                errors = errors.Take(500)
            });
        }

        // =========================================================================
        // 2. BATCH VALIDATION & RECONCILIATION REPORT (ACTA DE CARGA)
        // =========================================================================
        [HttpGet("portfolios/{batchId:int}/validation-report")]
        [Authorize(Policy = SecurityPolicies.CanViewAllPortfolios)]
        public async Task<IActionResult> GetBatchValidationReport(int batchId, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenantId();
            var batch = await _context.PortfolioBatches.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == batchId && b.TenantId == tenantId && !b.IsDeleted, cancellationToken);
            if (batch == null) return NotFound(new { message = "Lote de cartera no encontrado." });

            var accounts = await _context.PortfolioAccounts.AsNoTracking()
                .Where(a => a.TenantId == tenantId && a.PortfolioBatchId == batchId && !a.IsDeleted)
                .Select(a => new
                {
                    a.Id,
                    a.TotalDebt,
                    a.PaidAmount,
                    a.DaysPastDue,
                    a.Status,
                    a.AssignedCollectorId,
                    a.LastActionDate
                })
                .ToListAsync(cancellationToken);

            var assigned = accounts.Count(a => a.AssignedCollectorId.HasValue);
            var managed = accounts.Count(a => a.LastActionDate.HasValue);
            var contacted = accounts.Count(a => a.Status != PortfolioAccountStatus.Pending && a.Status != PortfolioAccountStatus.Unreachable);

            return Ok(new
            {
                batch.Id,
                batch.BatchCode,
                batch.Name,
                batch.SourceEntity,
                batch.FileName,
                batch.Currency,
                batch.ImportedBy,
                batch.CreationDate,
                batch.TotalRecords,
                batch.ValidRecords,
                batch.CreatedRecords,
                batch.UpdatedRecords,
                batch.SkippedDuplicates,
                batch.InvalidRecords,
                batch.TotalDebtAmount,
                activeAccountsCount = accounts.Count,
                assignedCount = assigned,
                unassignedCount = accounts.Count - assigned,
                managedCount = managed,
                coveragePct = accounts.Count > 0 ? Math.Round(managed * 100.0 / accounts.Count, 1) : 0,
                contactabilityPct = accounts.Count > 0 ? Math.Round(contacted * 100.0 / accounts.Count, 1) : 0,
                totalRecovered = accounts.Sum(a => a.PaidAmount),
                dpdDistribution = new[] { "0-30", "31-60", "61-90", "91-120", ">120" }.Select(bucket =>
                {
                    var group = accounts.Where(a => GetDpdBucket(a.DaysPastDue) == bucket).ToList();
                    return new { bucket, count = group.Count, amount = Math.Round(group.Sum(x => x.TotalDebt), 2) };
                })
            });
        }

        // =========================================================================
        // 3. SUPERVISOR PORTFOLIO MANAGEMENT CONSOLE (FILTERS + LIVE KPIs)
        // =========================================================================
        [HttpGet("portfolios/accounts")]
        [Authorize(Policy = SecurityPolicies.CanViewAllPortfolios)]
        public async Task<IActionResult> SearchPortfolioAccounts(
            [FromQuery] int? batchId = null,
            [FromQuery] int? bankId = null,
            [FromQuery] string? dpdBucket = null,
            [FromQuery] PortfolioAccountStatus? status = null,
            [FromQuery] int? collectorId = null,
            [FromQuery] bool unassignedOnly = false,
            [FromQuery] int? staleDays = null,
            [FromQuery] decimal? minBalance = null,
            [FromQuery] decimal? maxBalance = null,
            [FromQuery] string? search = null,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 25,
            CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenantId();
            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = _context.PortfolioAccounts.AsNoTracking()
                .Include(a => a.PortfolioBatch)
                .Include(a => a.AssignedCollector)
                .Where(a => a.TenantId == tenantId && !a.IsDeleted);

            if (batchId.HasValue) query = query.Where(a => a.PortfolioBatchId == batchId.Value);
            if (bankId.HasValue) query = query.Where(a => a.BankId == bankId.Value);
            if (status.HasValue) query = query.Where(a => a.Status == status.Value);
            if (unassignedOnly) query = query.Where(a => !a.AssignedCollectorId.HasValue);
            else if (collectorId.HasValue) query = query.Where(a => a.AssignedCollectorId == collectorId.Value);
            if (staleDays.HasValue && staleDays.Value > 0)
            {
                var cutoff = DateTime.UtcNow.AddDays(-staleDays.Value);
                query = query.Where(a => a.Status != PortfolioAccountStatus.Paid && (!a.LastActionDate.HasValue || a.LastActionDate < cutoff));
            }
            if (minBalance.HasValue) query = query.Where(a => (a.TotalDebt - a.PaidAmount) >= minBalance.Value);
            if (maxBalance.HasValue) query = query.Where(a => (a.TotalDebt - a.PaidAmount) <= maxBalance.Value);

            if (!string.IsNullOrWhiteSpace(dpdBucket))
            {
                query = dpdBucket switch
                {
                    "0-30" => query.Where(a => a.DaysPastDue <= 30),
                    "31-60" => query.Where(a => a.DaysPastDue >= 31 && a.DaysPastDue <= 60),
                    "61-90" => query.Where(a => a.DaysPastDue >= 61 && a.DaysPastDue <= 90),
                    "91-120" => query.Where(a => a.DaysPastDue >= 91 && a.DaysPastDue <= 120),
                    ">120" => query.Where(a => a.DaysPastDue > 120),
                    _ => query
                };
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(a =>
                    a.DebtorName.Contains(term) ||
                    a.DocumentNumber.Contains(term) ||
                    a.ExternalAccountNumber.Contains(term) ||
                    (a.Phone != null && a.Phone.Contains(term)));
            }

            var allForKpis = await query
                .Select(a => new
                {
                    a.TotalDebt,
                    a.PaidAmount,
                    a.AssignedCollectorId,
                    a.LastActionDate,
                    a.Status,
                    a.NextPromiseAmount
                })
                .ToListAsync(cancellationToken);

            var totalCount = allForKpis.Count;
            var assignedCount = allForKpis.Count(x => x.AssignedCollectorId.HasValue);
            var managedCount = allForKpis.Count(x => x.LastActionDate.HasValue);
            var contactedCount = allForKpis.Count(x => x.Status != PortfolioAccountStatus.Pending && x.Status != PortfolioAccountStatus.Unreachable);

            var items = await query
                .OrderByDescending(a => a.DaysPastDue)
                .ThenByDescending(a => a.TotalDebt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(a => new
                {
                    a.Id,
                    a.ClientId,
                    a.PortfolioBatchId,
                    batchName = a.PortfolioBatch.Name,
                    a.ExternalAccountNumber,
                    a.DocumentNumber,
                    a.DebtorName,
                    a.Phone,
                    a.TotalDebt,
                    a.PaidAmount,
                    remainingBalance = a.TotalDebt - a.PaidAmount > 0 ? a.TotalDebt - a.PaidAmount : 0,
                    a.DaysPastDue,
                    dpdBucket = a.DaysPastDue <= 30 ? "0-30" : a.DaysPastDue <= 60 ? "31-60" : a.DaysPastDue <= 90 ? "61-90" : a.DaysPastDue <= 120 ? "91-120" : ">120",
                    a.Status,
                    a.AssignedCollectorId,
                    assignedCollectorName = a.AssignedCollector != null ? a.AssignedCollector.FullName : null,
                    a.LastActionDate,
                    a.NextPromiseDate,
                    a.NextPromiseAmount
                })
                .ToListAsync(cancellationToken);

            var collectors = await _context.Users.AsNoTracking()
                .Include(u => u.Role)
                .Where(u => u.TenantId == tenantId && u.Active && !u.IsDeleted &&
                    (u.Role.Name == AppRoles.Collector || u.Role.Name == AppRoles.Supervisor || u.Role.Name == AppRoles.TenantAdmin))
                .OrderBy(u => u.FullName)
                .Select(u => new { u.Id, u.FullName, u.Username, role = u.Role.Name })
                .ToListAsync(cancellationToken);

            return Ok(new
            {
                kpis = new
                {
                    totalAccounts = totalCount,
                    totalBalance = Math.Round(allForKpis.Sum(x => Math.Max(0, x.TotalDebt - x.PaidAmount)), 2),
                    totalRecovered = Math.Round(allForKpis.Sum(x => x.PaidAmount), 2),
                    assignedCount,
                    unassignedCount = totalCount - assignedCount,
                    coveragePct = totalCount > 0 ? Math.Round(managedCount * 100.0 / totalCount, 1) : 0,
                    contactabilityPct = totalCount > 0 ? Math.Round(contactedCount * 100.0 / totalCount, 1) : 0,
                    activePromisesAmount = Math.Round(allForKpis.Sum(x => x.NextPromiseAmount ?? 0m), 2)
                },
                collectors,
                items,
                pageNumber,
                pageSize,
                totalCount
            });
        }

        // =========================================================================
        // 4. SELF-ASSIGN (SUPERVISOR TAKES ANY CASE), BULK ACTIONS & DPD-BUCKET ASSIGNMENT
        // =========================================================================
        [HttpPost("portfolios/accounts/{accountId:int}/take")]
        [Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public async Task<IActionResult> TakeAccount(int accountId, [FromQuery] string? reason = null, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenantId();
            var userId = _currentUser.UserId ?? throw new CreditFlow.Common.Exceptions.BusinessException("AUTH_REQUIRED", "Usuario requerido.", System.Net.HttpStatusCode.Unauthorized);

            var account = await _context.PortfolioAccounts
                .Include(a => a.AssignedCollector)
                .FirstOrDefaultAsync(a => a.Id == accountId && a.TenantId == tenantId && !a.IsDeleted, cancellationToken);
            if (account == null) return NotFound(new { message = "Cuenta no encontrada en este tenant." });

            var me = await _context.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId && u.Active && !u.IsDeleted, cancellationToken);
            if (me == null) return Forbid();

            var prevCollectorId = account.AssignedCollectorId;
            var prevCollectorName = account.AssignedCollector?.FullName ?? "Sin asignar";

            account.AssignedCollectorId = me.Id;
            account.AssignedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            await _auditService.LogAsync(
                "Asignacion",
                "SupervisorTakeCase",
                "PortfolioAccount",
                account.Id.ToString(),
                $"Supervisor {me.FullName} se autoasignó el caso #{account.Id} ({account.ExternalAccountNumber}). Anterior: {prevCollectorName}. Motivo: {reason ?? "Gestión directa de supervisión"}",
                oldValues: new { collectorId = prevCollectorId, collectorName = prevCollectorName },
                newValues: new { collectorId = me.Id, collectorName = me.FullName, reason },
                cancellationToken: cancellationToken);

            return Ok(new
            {
                account.Id,
                account.ExternalAccountNumber,
                assignedCollectorId = me.Id,
                assignedCollectorName = me.FullName
            });
        }

        public record BulkAccountActionRequest(
            List<int> AccountIds,
            string ActionType,
            int? CollectorId = null,
            PortfolioAccountStatus? NewStatus = null,
            string? Reason = null);

        [HttpPost("portfolios/bulk-action")]
        [Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public async Task<IActionResult> BulkAction([FromBody] BulkAccountActionRequest request, CancellationToken cancellationToken = default)
        {
            if (request.AccountIds == null || request.AccountIds.Count == 0)
                return BadRequest(new { message = "Selecciona al menos una cuenta." });

            var tenantId = RequireTenantId();
            var accounts = await _context.PortfolioAccounts
                .Where(a => a.TenantId == tenantId && !a.IsDeleted && request.AccountIds.Contains(a.Id))
                .ToListAsync(cancellationToken);

            if (accounts.Count == 0) return NotFound(new { message = "No se encontraron cuentas válidas." });

            var action = (request.ActionType ?? string.Empty).Trim();
            int affected = 0;

            if (action.Equals("Reassign", StringComparison.OrdinalIgnoreCase))
            {
                if (!request.CollectorId.HasValue)
                    return BadRequest(new { message = "Debes indicar el agente destino." });

                var targetUser = await _context.Users.AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == request.CollectorId.Value && u.TenantId == tenantId && u.Active && !u.IsDeleted, cancellationToken);
                if (targetUser == null) return BadRequest(new { message = "Agente destino inválido o inactivo." });

                foreach (var acc in accounts)
                {
                    acc.AssignedCollectorId = targetUser.Id;
                    acc.AssignedAt = DateTime.UtcNow;
                    affected++;
                }

                await _context.SaveChangesAsync(cancellationToken);
                await _auditService.LogAsync(
                    "Asignacion",
                    "BulkReassign",
                    "PortfolioAccount",
                    string.Join(",", accounts.Take(10).Select(a => a.Id)),
                    $"Reasignó {affected} cuenta(s) al agente {targetUser.FullName}. Motivo: {request.Reason ?? "Gestión operativa"}",
                    newValues: new { affected, collectorId = targetUser.Id, collectorName = targetUser.FullName, reason = request.Reason },
                    cancellationToken: cancellationToken);
            }
            else if (action.Equals("ChangeStatus", StringComparison.OrdinalIgnoreCase) && request.NewStatus.HasValue)
            {
                foreach (var acc in accounts)
                {
                    acc.Status = request.NewStatus.Value;
                    affected++;
                }
                await _context.SaveChangesAsync(cancellationToken);
                await _auditService.LogAsync(
                    "Carteras",
                    "BulkChangeStatus",
                    "PortfolioAccount",
                    string.Join(",", accounts.Take(10).Select(a => a.Id)),
                    $"Cambió estado de {affected} cuenta(s) a {request.NewStatus.Value}. Motivo: {request.Reason ?? "Actualización masiva"}",
                    newValues: new { affected, status = request.NewStatus.Value.ToString(), reason = request.Reason },
                    cancellationToken: cancellationToken);
            }
            else if (action.Equals("EscalateLegal", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var acc in accounts)
                {
                    acc.Status = PortfolioAccountStatus.LegalEscalation;
                    acc.EscalatedAt = DateTime.UtcNow;
                    affected++;
                }
                await _context.SaveChangesAsync(cancellationToken);
                await _auditService.LogAsync(
                    "Carteras",
                    "BulkEscalateLegal",
                    "PortfolioAccount",
                    string.Join(",", accounts.Take(10).Select(a => a.Id)),
                    $"Escaló {affected} cuenta(s) a Cobranza Legal. Motivo: {request.Reason ?? "Mora crítica"}",
                    newValues: new { affected, reason = request.Reason },
                    cancellationToken: cancellationToken);
            }
            else
            {
                return BadRequest(new { message = "Acción masiva no soportada (use Reassign, ChangeStatus o EscalateLegal)." });
            }

            return Ok(new { affectedCount = affected, actionType = action });
        }

        public record AssignByBucketRequest(
            string DpdBucket,
            List<int> CollectorIds,
            string Strategy = "BalancedByAmount",
            bool OnlyUnassigned = true,
            int? MaxPerCollector = null);

        [HttpPost("portfolios/{batchId:int}/assign-by-bucket")]
        [Authorize(Policy = SecurityPolicies.CanManagePortfolios)]
        public async Task<IActionResult> AssignByBucket(int batchId, [FromBody] AssignByBucketRequest request, CancellationToken cancellationToken = default)
        {
            if (request.CollectorIds == null || request.CollectorIds.Count == 0)
                return BadRequest(new { message = "Selecciona al menos un agente activo." });

            var tenantId = RequireTenantId();
            var activeCollectors = await _context.Users.AsNoTracking()
                .Where(u => u.TenantId == tenantId && u.Active && !u.IsDeleted && request.CollectorIds.Contains(u.Id))
                .Select(u => new { u.Id, u.FullName })
                .ToListAsync(cancellationToken);
            if (activeCollectors.Count == 0)
                return BadRequest(new { message = "Ninguno de los agentes seleccionados está activo." });

            var query = _context.PortfolioAccounts
                .Where(a => a.TenantId == tenantId && a.PortfolioBatchId == batchId && !a.IsDeleted && a.Status != PortfolioAccountStatus.Paid);
            if (request.OnlyUnassigned) query = query.Where(a => !a.AssignedCollectorId.HasValue);

            query = request.DpdBucket switch
            {
                "0-30" => query.Where(a => a.DaysPastDue <= 30),
                "31-60" => query.Where(a => a.DaysPastDue >= 31 && a.DaysPastDue <= 60),
                "61-90" => query.Where(a => a.DaysPastDue >= 61 && a.DaysPastDue <= 90),
                "91-120" => query.Where(a => a.DaysPastDue >= 91 && a.DaysPastDue <= 120),
                ">120" => query.Where(a => a.DaysPastDue > 120),
                _ => query
            };

            var accounts = await query.OrderByDescending(a => a.TotalDebt).ToListAsync(cancellationToken);
            if (accounts.Count == 0)
                return Ok(new { assignedCount = 0, message = "No hay cuentas disponibles para ese tramo DPD." });

            var loadAmount = activeCollectors.ToDictionary(c => c.Id, _ => 0m);
            var loadCount = activeCollectors.ToDictionary(c => c.Id, _ => 0);
            int idx = 0;
            int assigned = 0;

            foreach (var acc in accounts)
            {
                var eligible = activeCollectors
                    .Where(c => !request.MaxPerCollector.HasValue || loadCount[c.Id] < request.MaxPerCollector.Value)
                    .ToList();
                if (eligible.Count == 0) break;

                int chosenId = request.Strategy.Equals("BalancedByAmount", StringComparison.OrdinalIgnoreCase)
                    ? eligible.OrderBy(c => loadAmount[c.Id]).ThenBy(c => loadCount[c.Id]).First().Id
                    : eligible[idx++ % eligible.Count].Id;

                acc.AssignedCollectorId = chosenId;
                acc.AssignedAt = DateTime.UtcNow;
                loadAmount[chosenId] += acc.TotalDebt;
                loadCount[chosenId] += 1;
                assigned++;
            }

            await _context.SaveChangesAsync(cancellationToken);

            await _auditService.LogAsync(
                "Asignacion",
                "AssignByDpdBucket",
                "PortfolioBatch",
                batchId.ToString(),
                $"Asignó {assigned} cuenta(s) del lote #{batchId} (tramo {request.DpdBucket}, estrategia {request.Strategy}) entre {activeCollectors.Count} agente(s).",
                newValues: new { batchId, request.DpdBucket, request.Strategy, assigned, distribution = loadCount },
                cancellationToken: cancellationToken);

            return Ok(new
            {
                assignedCount = assigned,
                dpdBucket = request.DpdBucket,
                strategy = request.Strategy,
                breakdown = activeCollectors.Select(c => new
                {
                    collectorId = c.Id,
                    collectorName = c.FullName,
                    assignedAccounts = loadCount[c.Id],
                    assignedAmount = Math.Round(loadAmount[c.Id], 2)
                })
            });
        }

        private static string GetDpdBucket(int dpd) =>
            dpd <= 30 ? "0-30" : dpd <= 60 ? "31-60" : dpd <= 90 ? "61-90" : dpd <= 120 ? "91-120" : ">120";

        private static string Normalize(string s) =>
            (s ?? string.Empty).Trim().ToLowerInvariant()
                .Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u")
                .Replace(" ", "").Replace("_", "").Replace("-", "");

        private static string Pick(Dictionary<string, string> row, params string[] keys)
        {
            foreach (var k in keys)
            {
                var nk = Normalize(k);
                if (row.TryGetValue(nk, out var val) && !string.IsNullOrWhiteSpace(val))
                    return val.Trim();
            }
            return string.Empty;
        }

        private static bool TryParseDecimal(string raw, out decimal value)
        {
            value = 0m;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            var cleaned = raw.Replace("$", "").Replace("RD", "", StringComparison.OrdinalIgnoreCase).Replace("DOP", "", StringComparison.OrdinalIgnoreCase).Replace(",", "").Trim();
            return decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
        }

        private static List<Dictionary<string, string>> ParseTabularRows(byte[] bytes, string ext)
        {
            var result = new List<Dictionary<string, string>>();
            if (ext == ".csv")
            {
                using var ms = new MemoryStream(bytes);
                using var reader = new StreamReader(ms);
                var cfg = new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    HasHeaderRecord = true,
                    MissingFieldFound = null,
                    BadDataFound = null
                };
                using var csv = new CsvReader(reader, cfg);
                if (!csv.Read() || !csv.ReadHeader()) return result;
                var headers = (csv.HeaderRecord ?? Array.Empty<string>()).Select(Normalize).ToArray();
                while (csv.Read())
                {
                    var dict = new Dictionary<string, string>();
                    for (int i = 0; i < headers.Length; i++)
                    {
                        if (!string.IsNullOrWhiteSpace(headers[i]))
                            dict[headers[i]] = csv.GetField(i) ?? string.Empty;
                    }
                    if (dict.Values.Any(v => !string.IsNullOrWhiteSpace(v)))
                        result.Add(dict);
                }
            }
            else
            {
                using var ms = new MemoryStream(bytes);
                using var wb = new XLWorkbook(ms);
                var ws = wb.Worksheets.First();
                var range = ws.RangeUsed();
                if (range == null) return result;
                var firstRow = range.FirstRow();
                var headers = firstRow.Cells().Select(c => Normalize(c.GetFormattedString())).ToArray();
                foreach (var row in range.RowsUsed().Skip(1))
                {
                    var dict = new Dictionary<string, string>();
                    int idx = 0;
                    foreach (var cell in row.Cells(1, headers.Length))
                    {
                        if (idx < headers.Length && !string.IsNullOrWhiteSpace(headers[idx]))
                            dict[headers[idx]] = cell.GetFormattedString().Trim();
                        idx++;
                    }
                    if (dict.Values.Any(v => !string.IsNullOrWhiteSpace(v)))
                        result.Add(dict);
                }
            }
            return result;
        }
    }
}

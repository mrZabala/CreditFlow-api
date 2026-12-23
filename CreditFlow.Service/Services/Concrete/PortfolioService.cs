using ClosedXML.Excel;
using CreditFlow.BussinesLogic.Dtos.Portfolios;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Enums;
using CreditFlow.Common.Exceptions;
using CreditFlow.Common.Models;
using CreditFlow.Common.Services;
using CreditFlow.DataAccess;
using CreditFlow.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class PortfolioService : IPortfolioService
    {
        private const long MaxFileSize = 20 * 1024 * 1024;
        private readonly CreditFlowDbContext _context;
        private readonly ICurrentUserService _currentUser;
        public PortfolioService(CreditFlowDbContext context, ICurrentUserService currentUser) { _context = context; _currentUser = currentUser; }

        public async Task<PortfolioPreviewResponseDto> PreviewAsync(IFormFile file, CancellationToken cancellationToken = default)
        {
            var rows = await ReadRowsAsync(file, cancellationToken);
            return BuildPreview(file.FileName, rows);
        }

        public async Task<PortfolioBatchDto> ImportAsync(IFormFile file, string name, string sourceEntity, string currency, PortfolioCollectionType collectionType, string? columnMappingJson, CancellationToken cancellationToken = default)
        {
            if (!new[] { "DOP", "USD", "EUR" }.Contains(currency, StringComparer.OrdinalIgnoreCase)) throw new BusinessException("PORT_002", "La moneda no es válida.", HttpStatusCode.BadRequest);
            var rows = await ReadRowsAsync(file, cancellationToken); var preview = BuildPreview(file.FileName, rows); var tenant = RequireTenant();
            var batch = new PortfolioBatch { TenantId = tenant, BatchCode = $"CART-{DateTime.UtcNow:yyyy}-{await _context.PortfolioBatches.CountAsync(cancellationToken) + 1:0000}", Name = name.Trim(), SourceEntity = sourceEntity.Trim(), Currency = currency.ToUpperInvariant(), CollectionType = collectionType, FileName = file.FileName, FileType = Path.GetExtension(file.FileName).TrimStart('.').ToLowerInvariant(), TotalRecords = preview.TotalRowsDetected, ValidRecords = preview.ValidRows, InvalidRecords = preview.InvalidRows, TotalDebtAmount = preview.TotalDebtAmount, ImportedBy = _currentUser.Username };
            foreach (var row in rows.Where(IsValid)) batch.Accounts.Add(ToAccount(batch, row));
            _context.PortfolioBatches.Add(batch); await _context.SaveChangesAsync(cancellationToken); return Map(batch);
        }

        public async Task<PagedResponseDto<PortfolioBatchDto>> GetPagedAsync(int pageNumber, int pageSize, string? search, CancellationToken cancellationToken = default) { var q = _context.PortfolioBatches.Include(x => x.Accounts).Where(x => x.TenantId == RequireTenant()).AsNoTracking(); if (!string.IsNullOrWhiteSpace(search)) q = q.Where(x => x.Name.Contains(search) || x.SourceEntity.Contains(search)); var total = await q.CountAsync(cancellationToken); var items = await q.OrderByDescending(x => x.CreationDate).Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken); return new() { Items = items.Select(Map).ToList(), PageNumber = pageNumber, PageSize = pageSize, TotalCount = total }; }
        public async Task<PortfolioBatchDto> GetAsync(int id, CancellationToken cancellationToken = default) => Map(await _context.PortfolioBatches.Include(x => x.Accounts).FirstOrDefaultAsync(x => x.Id == id && x.TenantId == RequireTenant(), cancellationToken) ?? throw NotFound());
        public async Task<PagedResponseDto<PortfolioAccountDto>> GetAccountsAsync(int id, int pageNumber, int pageSize, string? search, CancellationToken cancellationToken = default) { var q = _context.PortfolioAccounts.Include(x => x.PortfolioBatch).Include(x => x.AssignedCollector).Where(x => x.PortfolioBatchId == id && x.TenantId == RequireTenant()).AsNoTracking(); if (!string.IsNullOrWhiteSpace(search)) q = q.Where(x => x.DebtorName.Contains(search) || x.DocumentNumber.Contains(search) || x.ExternalAccountNumber.Contains(search)); var total = await q.CountAsync(cancellationToken); return new() { Items = await q.OrderBy(x => x.Id).Skip((pageNumber - 1) * pageSize).Take(pageSize).Select(MapAccountExpression()).ToListAsync(cancellationToken), PageNumber = pageNumber, PageSize = pageSize, TotalCount = total }; }
        public async Task<PagedResponseDto<PortfolioAccountDto>> GetMyAssignmentsAsync(int pageNumber, int pageSize, string? search, PortfolioAccountStatus? status = null, string? quickFilter = null, CancellationToken cancellationToken = default)
        {
            var id = RequireUser();
            var tenantId = RequireTenant();
            var today = DateTime.UtcNow.Date;
            var tomorrow = today.AddDays(1);
            var q = _context.PortfolioAccounts
                .Include(x => x.PortfolioBatch)
                .Include(x => x.AssignedCollector)
                .Where(x => x.TenantId == tenantId && x.AssignedCollectorId == id)
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                q = q.Where(x =>
                    x.DebtorName.Contains(term) ||
                    x.DocumentNumber.Contains(term) ||
                    x.Phone.Contains(term) ||
                    (x.SecondaryPhone != null && x.SecondaryPhone.Contains(term)) ||
                    x.ExternalAccountNumber.Contains(term));
            }

            if (status.HasValue)
                q = q.Where(x => x.Status == status.Value);

            if (!string.IsNullOrWhiteSpace(quickFilter))
            {
                q = quickFilter.Trim().ToLowerInvariant() switch
                {
                    "overdue_promises" => q.Where(x => x.Status != PortfolioAccountStatus.Paid && x.NextPromiseDate != null && x.NextPromiseDate < tomorrow),
                    "pending_today" => q.Where(x => x.Status != PortfolioAccountStatus.Paid && (x.LastActionDate == null || x.LastActionDate < today)),
                    "promises" => q.Where(x => x.Status == PortfolioAccountStatus.PromiseToPay),
                    "uncontacted" => q.Where(x => x.Status == PortfolioAccountStatus.Pending && x.LastActionDate == null),
                    "paid" => q.Where(x => x.Status == PortfolioAccountStatus.Paid),
                    _ => q
                };
            }

            var total = await q.CountAsync(cancellationToken);

            // Collection priority ordering:
            // 0: Overdue or due-today promises (unpaid)
            // 1: Unpaid accounts ordered by highest DaysPastDue, highest TotalDebt, oldest/missing LastActionDate
            // 2: Paid accounts last
            var ordered = q
                .OrderBy(x => x.Status == PortfolioAccountStatus.Paid
                    ? 2
                    : (x.NextPromiseDate != null && x.NextPromiseDate < tomorrow ? 0 : 1))
                .ThenBy(x => x.NextPromiseDate ?? DateTime.MaxValue)
                .ThenByDescending(x => x.DaysPastDue)
                .ThenByDescending(x => x.TotalDebt)
                .ThenBy(x => x.LastActionDate ?? DateTime.MinValue);

            return new()
            {
                Items = await ordered
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .Select(MapAccountExpression())
                    .ToListAsync(cancellationToken),
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        public async Task<MyPortfolioSummaryDto> GetMySummaryAsync(CancellationToken cancellationToken = default)
        {
            var id = RequireUser();
            var tenantId = RequireTenant();
            var today = DateTime.UtcNow.Date;
            var tomorrow = today.AddDays(1);

            var q = _context.PortfolioAccounts.AsNoTracking().Where(x => x.TenantId == tenantId && x.AssignedCollectorId == id);
            var totalAssigned = await q.CountAsync(cancellationToken);
            var pendingCount = await q.CountAsync(x => x.Status == PortfolioAccountStatus.Pending, cancellationToken);
            var contactedCount = await q.CountAsync(x => x.Status == PortfolioAccountStatus.Contacted, cancellationToken);
            var promiseToPayCount = await q.CountAsync(x => x.Status == PortfolioAccountStatus.PromiseToPay, cancellationToken);
            var paidCount = await q.CountAsync(x => x.Status == PortfolioAccountStatus.Paid, cancellationToken);
            var overduePromisesCount = await q.CountAsync(x => x.Status != PortfolioAccountStatus.Paid && x.NextPromiseDate != null && x.NextPromiseDate < today, cancellationToken);
            var promisesTodayCount = await q.CountAsync(x => x.Status != PortfolioAccountStatus.Paid && x.NextPromiseDate != null && x.NextPromiseDate >= today && x.NextPromiseDate < tomorrow, cancellationToken);
            var uncontactedCount = await q.CountAsync(x => x.Status == PortfolioAccountStatus.Pending && x.LastActionDate == null, cancellationToken);
            var attendedClientsCount = await q.CountAsync(x => x.LastActionDate != null || x.Status != PortfolioAccountStatus.Pending, cancellationToken);
            var totalAssignedDebt = await q.SumAsync(x => (decimal?)x.TotalDebt, cancellationToken) ?? 0m;
            var recoveredAmount = await q.Where(x => x.Status == PortfolioAccountStatus.Paid).SumAsync(x => (decimal?)x.TotalDebt, cancellationToken) ?? 0m;
            var actionsToday = await _context.PortfolioAccountActions.AsNoTracking().CountAsync(x => x.TenantId == tenantId && x.CreatedByUserId == id && x.ActionDate >= today && x.ActionDate < tomorrow, cancellationToken);

            var activeGoal = await _context.CollectorGoals.AsNoTracking()
                .Where(x => x.TenantId == tenantId && x.UserId == id && !x.IsDeleted)
                .OrderByDescending(x => x.IsCurrent)
                .ThenByDescending(x => x.GoalDueDate)
                .FirstOrDefaultAsync(cancellationToken);

            var userTeam = await _context.Users.AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => x.Team != null ? new { x.Team.Name, SupervisorName = x.Team.SupervisorUser != null ? x.Team.SupervisorUser.FullName : null } : null)
                .FirstOrDefaultAsync(cancellationToken);

            var goalAmount = activeGoal?.CollectionGoalAmount ?? 0m;
            var goalPct = goalAmount > 0m ? Math.Min(100m, Math.Round((recoveredAmount / goalAmount) * 100m, 2)) : 0m;
            var daysRemaining = activeGoal != null ? Math.Max(0, (activeGoal.GoalDueDate.Date - today).Days) : 0;

            return new()
            {
                TotalAssigned = totalAssigned,
                PendingCount = pendingCount,
                ContactedCount = contactedCount,
                PromiseToPayCount = promiseToPayCount,
                PaidCount = paidCount,
                OverduePromisesCount = overduePromisesCount,
                PromisesTodayCount = promisesTodayCount,
                UncontactedCount = uncontactedCount,
                AttendedClientsCount = attendedClientsCount,
                TargetClientsCount = activeGoal?.TargetClientsCount ?? totalAssigned,
                TotalAssignedDebt = totalAssignedDebt,
                RecoveredAmount = recoveredAmount,
                ActionsToday = actionsToday,
                CollectionGoalAmount = goalAmount,
                GoalCompletionPercentage = goalPct,
                GoalDueDate = activeGoal?.GoalDueDate,
                DaysRemaining = daysRemaining,
                Currency = activeGoal?.Currency ?? "DOP",
                TeamName = userTeam?.Name,
                SupervisorName = userTeam?.SupervisorName
            };
        }

        public async Task<MyPortfolioQueueDto> GetMyQueueAsync(int pageNumber, int pageSize, string? search, PortfolioAccountStatus? status = null, string? quickFilter = null, CancellationToken cancellationToken = default)
        {
            var summary = await GetMySummaryAsync(cancellationToken);
            var accounts = await GetMyAssignmentsAsync(pageNumber, pageSize, search, status, quickFilter, cancellationToken);
            return new MyPortfolioQueueDto { Summary = summary, Accounts = accounts };
        }
        public async Task<AssignPortfolioResponseDto> AssignAsync(int id, AssignPortfolioRequestDto request, CancellationToken cancellationToken = default) { if (request.CollectorIds.Count == 0) throw new BusinessException("PORT_001", "Debe indicar gestores.", HttpStatusCode.BadRequest); var batch = await _context.PortfolioBatches.Include(x => x.Accounts).FirstOrDefaultAsync(x => x.Id == id && x.TenantId == RequireTenant(), cancellationToken) ?? throw NotFound(); var users = await _context.Users.Include(x => x.Role).Where(x => request.CollectorIds.Contains(x.Id) && x.TenantId == RequireTenant() && x.Active && !x.IsDeleted && x.Role.Name == AppRoles.Collector).ToListAsync(cancellationToken); if (users.Count != request.CollectorIds.Count) throw new BusinessException("PORT_001", "Hay gestores inválidos.", HttpStatusCode.BadRequest); var accounts = batch.Accounts.Where(x => x.Status != PortfolioAccountStatus.Paid && (!request.OnlyUnassigned || !x.AssignedCollectorId.HasValue)).ToList(); if (request.Strategy == SplitStrategy.BalancedByAmount) accounts = accounts.OrderByDescending(x => x.TotalDebt).ToList(); var sums = users.ToDictionary(x => x.Id, _ => 0m); for (var i = 0; i < accounts.Count; i++) { var user = request.Strategy == SplitStrategy.EqualCount ? users[i % users.Count] : users.OrderBy(x => sums[x.Id]).First(); accounts[i].AssignedCollectorId = user.Id; accounts[i].AssignedAt = DateTime.UtcNow; sums[user.Id] += accounts[i].TotalDebt; } batch.Status = PortfolioBatchStatus.Assigned; await _context.SaveChangesAsync(cancellationToken); return new() { BatchId = id, AssignedTotal = accounts.Count, Distribution = users.Select(x => new CollectorDistributionDto { CollectorId = x.Id, CollectorName = x.FullName, CollectorUsername = x.Username, AssignedAccounts = accounts.Count(a => a.AssignedCollectorId == x.Id), AssignedDebt = sums[x.Id] }).ToList() }; }
        public async Task<PortfolioAccountActionDto> AddActionAsync(int accountId, LogAccountActionRequestDto request, CancellationToken cancellationToken = default) { var account = await _context.PortfolioAccounts.Include(x => x.PortfolioBatch).FirstOrDefaultAsync(x => x.Id == accountId && x.TenantId == RequireTenant(), cancellationToken) ?? throw NotFound(); if (_currentUser.Role == AppRoles.Collector && account.AssignedCollectorId != RequireUser()) throw new BusinessException("AUTH_FORBIDDEN", "La cuenta no está asignada al gestor.", HttpStatusCode.Forbidden); if (request.Outcome == CollectionOutcome.PromiseToPay && request.PromiseDate <= DateTime.UtcNow) throw new BusinessException("COLL_001", "La fecha de promesa debe ser futura.", HttpStatusCode.BadRequest); if (request.Outcome == CollectionOutcome.PromiseToPay && request.PromisedAmount <= 0) throw new BusinessException("COLL_002", "El monto prometido debe ser positivo.", HttpStatusCode.BadRequest); var action = new PortfolioAccountAction { TenantId = account.TenantId, PortfolioAccountId = accountId, ActionDate = DateTime.UtcNow, Channel = request.Channel, Outcome = request.Outcome, ResultingStatus = request.NewStatus, Notes = request.Notes, PromiseDate = request.PromiseDate, PromisedAmount = request.PromisedAmount, CreatedByUserId = RequireUser() }; account.Status = request.NewStatus; account.LastActionDate = action.ActionDate; account.NextPromiseDate = request.PromiseDate; account.NextPromiseAmount = request.PromisedAmount; if (account.PortfolioBatch.Status == PortfolioBatchStatus.Assigned) account.PortfolioBatch.Status = PortfolioBatchStatus.InProgress; _context.PortfolioAccountActions.Add(action); await _context.SaveChangesAsync(cancellationToken); if (await _context.PortfolioAccounts.Where(x => x.PortfolioBatchId == account.PortfolioBatchId).AllAsync(x => x.Status == PortfolioAccountStatus.Paid, cancellationToken)) { account.PortfolioBatch.Status = PortfolioBatchStatus.Completed; await _context.SaveChangesAsync(cancellationToken); } return new() { Id = action.Id, PortfolioAccountId = accountId, ActionDate = action.ActionDate, Channel = action.Channel, Outcome = action.Outcome, ResultingStatus = action.ResultingStatus, Notes = action.Notes, PromiseDate = action.PromiseDate, PromisedAmount = action.PromisedAmount, CreatedBy = _currentUser.Username }; }
        public async Task<IReadOnlyList<PortfolioAccountActionDto>> GetActionsAsync(int accountId, CancellationToken cancellationToken = default) { var account = await _context.PortfolioAccounts.FirstOrDefaultAsync(x => x.Id == accountId && x.TenantId == RequireTenant(), cancellationToken) ?? throw NotFound(); if (_currentUser.Role == AppRoles.Collector && account.AssignedCollectorId != RequireUser()) throw new BusinessException("AUTH_FORBIDDEN", "La cuenta no está asignada al gestor.", HttpStatusCode.Forbidden); return await _context.PortfolioAccountActions.Where(x => x.PortfolioAccountId == accountId).OrderByDescending(x => x.ActionDate).Select(x => new PortfolioAccountActionDto { Id = x.Id, PortfolioAccountId = x.PortfolioAccountId, ActionDate = x.ActionDate, Channel = x.Channel, Outcome = x.Outcome, ResultingStatus = x.ResultingStatus, Notes = x.Notes, PromiseDate = x.PromiseDate, PromisedAmount = x.PromisedAmount, CreatedBy = x.CreateBy }).ToListAsync(cancellationToken); }
        public async Task ArchiveAsync(int id, CancellationToken cancellationToken = default) { var batch = await _context.PortfolioBatches.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == RequireTenant(), cancellationToken) ?? throw NotFound(); batch.IsDeleted = true; batch.Status = PortfolioBatchStatus.Archived; await _context.SaveChangesAsync(cancellationToken); }
        public async Task<IReadOnlyList<PortfolioMappingTemplateDto>> GetTemplatesAsync(CancellationToken cancellationToken = default) => await _context.PortfolioMappingTemplates.Where(x => x.TenantId == RequireTenant()).Select(x => new PortfolioMappingTemplateDto { Id = x.Id, Name = x.Name, SourceEntity = x.SourceEntity, Currency = x.Currency }).ToListAsync(cancellationToken);
        public async Task DeleteTemplateAsync(int id, CancellationToken cancellationToken = default) { var template = await _context.PortfolioMappingTemplates.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == RequireTenant(), cancellationToken) ?? throw NotFound(); template.IsDeleted = true; await _context.SaveChangesAsync(cancellationToken); }

        private async Task<List<Dictionary<string, string>>> ReadRowsAsync(IFormFile file, CancellationToken cancellationToken) { if (file == null || file.Length == 0 || file.Length > MaxFileSize) throw new BusinessException("PORT_FILE_001", "El archivo es obligatorio y no debe exceder 20 MB.", HttpStatusCode.BadRequest); var ext = Path.GetExtension(file.FileName).ToLowerInvariant(); if (ext is ".xlsx" or ".xls") return ReadExcel(file); if (ext == ".pdf") return ReadPdf(file); using var stream = file.OpenReadStream(); using var reader = new StreamReader(stream, Encoding.UTF8, true); var text = await reader.ReadToEndAsync(cancellationToken); var lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries); if (lines.Length == 0) return new(); var delimiter = new[] { ',', ';', '|', '\t' }.OrderByDescending(x => lines[0].Count(c => c == x)).First(); var headers = lines[0].Split(delimiter).Select(Normalize).ToArray(); return lines.Skip(1).Select(line => headers.Zip(line.Split(delimiter), (h, v) => new { h, v }).ToDictionary(x => x.h, x => x.v.Trim())).ToList(); }
        private static List<Dictionary<string, string>> ReadExcel(IFormFile file) { using var stream = file.OpenReadStream(); using var workbook = new XLWorkbook(stream); var sheet = workbook.Worksheets.First(); var headers = sheet.FirstRowUsed().Cells().Select(x => Normalize(x.GetString())).ToArray(); return sheet.RowsUsed().Skip(1).Select(row => headers.Select((h, i) => new { h, v = row.Cell(i + 1).GetString() }).ToDictionary(x => x.h, x => x.v.Trim())).ToList(); }
        private static List<Dictionary<string, string>> ReadPdf(IFormFile file) { using var stream = file.OpenReadStream(); using var reader = new StreamReader(stream, Encoding.UTF8, true); var text = reader.ReadToEnd(); return text.Split('\n').Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => new Dictionary<string, string> { ["debtorname"] = x.Trim() }).ToList(); }
        private static PortfolioPreviewResponseDto BuildPreview(string fileName, List<Dictionary<string, string>> rows) { var result = new PortfolioPreviewResponseDto { FileName = fileName, FileType = Path.GetExtension(fileName).TrimStart('.').ToLowerInvariant(), TotalRowsDetected = rows.Count, DetectedColumns = rows.SelectMany(x => x.Keys).Distinct().ToList() }; var valid = rows.Where(IsValid).ToList(); result.ValidRows = valid.Count; result.InvalidRows = rows.Count - valid.Count; result.TotalDebtAmount = valid.Sum(GetDebt); result.SampleRows = rows.Take(15).Select((x, i) => new PortfolioSampleRowDto { RowNumber = i + 2, DocumentNumber = Get(x, "documentnumber", "documento", "cedula"), DebtorName = Get(x, "debtorname", "nombre", "cliente"), ExternalAccountNumber = Get(x, "externalaccountnumber", "cuenta", "tarjeta", "account"), Phone = Get(x, "phone", "telefono", "celular"), TotalDebt = GetDebt(x), DaysPastDue = int.TryParse(Get(x, "dayspastdue", "dias_atraso", "dpd"), out var d) ? d : 0, ProductName = Get(x, "productname", "producto"), ExtraData = x, IsValid = IsValid(x), ValidationError = IsValid(x) ? null : "Documento o cuenta, deudor y deuda válida son requeridos" }).ToList(); result.SuggestedMapping = new PortfolioColumnMappingDto { DocumentNumber = Find(result.DetectedColumns, "documentnumber", "documento", "cedula"), DebtorName = Find(result.DetectedColumns, "debtorname", "nombre", "cliente"), ExternalAccountNumber = Find(result.DetectedColumns, "externalaccountnumber", "cuenta", "tarjeta", "account"), TotalDebt = Find(result.DetectedColumns, "totaldebt", "deuda", "saldo", "balance") }; return result; }
        private static bool IsValid(Dictionary<string, string> x) => (!string.IsNullOrWhiteSpace(Get(x, "documentnumber", "documento", "cedula")) || !string.IsNullOrWhiteSpace(Get(x, "externalaccountnumber", "cuenta", "tarjeta", "account"))) && !string.IsNullOrWhiteSpace(Get(x, "debtorname", "nombre", "cliente")) && GetDebt(x) >= 0;
        private static PortfolioAccount ToAccount(PortfolioBatch b, Dictionary<string, string> x) => new() { TenantId = b.TenantId, ExternalAccountNumber = Get(x, "externalaccountnumber", "cuenta", "tarjeta", "account"), DocumentNumber = Get(x, "documentnumber", "documento", "cedula"), DebtorName = Get(x, "debtorname", "nombre", "cliente"), Phone = Get(x, "phone", "telefono", "celular"), ProductName = Get(x, "productname", "producto"), TotalDebt = GetDebt(x), DaysPastDue = int.TryParse(Get(x, "dayspastdue", "dias_atraso", "dpd"), out var d) ? d : 0, ExtraDataJson = JsonSerializer.Serialize(x) };
        private static decimal GetDebt(Dictionary<string, string> x) => decimal.TryParse(Get(x, "totaldebt", "deuda", "saldo", "balance", "monto"), NumberStyles.Any, CultureInfo.InvariantCulture, out var value) ? value : -1;
        private static string Get(Dictionary<string, string> x, params string[] keys) => keys.Select(Normalize).Select(k => x.TryGetValue(k, out var v) ? v : string.Empty).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? string.Empty;
        private static string? Find(IEnumerable<string> columns, params string[] keys) => columns.FirstOrDefault(c => keys.Contains(c)); private static string Normalize(string x) => x.Trim().ToLowerInvariant().Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u").Replace(" ", "").Replace("_", "");
        private static decimal GetDebtValue(PortfolioAccount x) => x.TotalDebt; private static PortfolioBatchDto Map(PortfolioBatch x) => new() { Id = x.Id, BatchCode = x.BatchCode, Name = x.Name, SourceEntity = x.SourceEntity, Currency = x.Currency, CollectionType = x.CollectionType, FileName = x.FileName, FileType = x.FileType, TotalRecords = x.TotalRecords, ValidRecords = x.ValidRecords, InvalidRecords = x.InvalidRecords, AssignedRecords = x.Accounts.Count(a => a.AssignedCollectorId.HasValue), UnassignedRecords = x.Accounts.Count(a => !a.AssignedCollectorId.HasValue), TotalDebtAmount = x.TotalDebtAmount, Status = x.Status, ImportedBy = x.ImportedBy, CreationDate = x.CreationDate }; private static System.Linq.Expressions.Expression<Func<PortfolioAccount, PortfolioAccountDto>> MapAccountExpression() => x => new PortfolioAccountDto { Id = x.Id, PortfolioBatchId = x.PortfolioBatchId, BatchCode = x.PortfolioBatch.BatchCode, BatchName = x.PortfolioBatch.Name, SourceEntity = x.PortfolioBatch.SourceEntity, Currency = x.PortfolioBatch.Currency, CollectionType = x.PortfolioBatch.CollectionType, ExternalAccountNumber = x.ExternalAccountNumber, DocumentNumber = x.DocumentNumber, DebtorName = x.DebtorName, Phone = x.Phone, SecondaryPhone = x.SecondaryPhone, Email = x.Email, Address = x.Address, ProductName = x.ProductName, PrincipalBalance = x.PrincipalBalance, InterestBalance = x.InterestBalance, LateFeeBalance = x.LateFeeBalance, TotalDebt = x.TotalDebt, DaysPastDue = x.DaysPastDue, Status = x.Status, AssignedCollectorId = x.AssignedCollectorId, AssignedCollectorName = x.AssignedCollector != null ? x.AssignedCollector.FullName : null, AssignedAt = x.AssignedAt, LastActionDate = x.LastActionDate, NextPromiseDate = x.NextPromiseDate, NextPromiseAmount = x.NextPromiseAmount, Notes = x.Notes }; private int RequireTenant() => _currentUser.TenantId ?? throw new BusinessException("TENANT_CONTEXT_REQUIRED", "El tenant activo es obligatorio.", HttpStatusCode.Forbidden); private int RequireUser() => _currentUser.UserId ?? throw new BusinessException("AUTH_REQUIRED", "El usuario autenticado es obligatorio.", HttpStatusCode.Unauthorized); private static BusinessException NotFound() => new("PORT_404", "Cartera o cuenta no encontrada.", HttpStatusCode.NotFound);
    }
}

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
        private readonly IAttendanceService _attendanceService;
        public PortfolioService(CreditFlowDbContext context, ICurrentUserService currentUser, IAttendanceService attendanceService) { _context = context; _currentUser = currentUser; _attendanceService = attendanceService; }

        public async Task<PortfolioPreviewResponseDto> PreviewAsync(IFormFile file, CancellationToken cancellationToken = default)
        {
            var rows = await ReadRowsAsync(file, cancellationToken);
            return BuildPreview(file.FileName, rows);
        }

        public async Task<PortfolioBatchDto> ImportAsync(IFormFile file, string name, string sourceEntity, string currency, PortfolioCollectionType collectionType, string? columnMappingJson, int? bankId = null, CancellationToken cancellationToken = default)
        {
            if (!new[] { "DOP", "USD", "EUR" }.Contains(currency, StringComparer.OrdinalIgnoreCase))
                throw new BusinessException("PORT_002", "La moneda no es válida.", HttpStatusCode.BadRequest);

            var rows = await ReadRowsAsync(file, cancellationToken);
            var preview = BuildPreview(file.FileName, rows);
            var tenant = RequireTenant();

            // Resolve or auto-create Bank for composite upsert key (TenantId, BankId, ExternalAccountNumber)
            Bank? bank = null;
            if (bankId.HasValue)
            {
                bank = await _context.Banks.FirstOrDefaultAsync(x => x.Id == bankId.Value && x.TenantId == tenant, cancellationToken)
                    ?? throw new BusinessException("BANK_404", "El banco seleccionado no existe.", HttpStatusCode.NotFound);
            }
            else if (!string.IsNullOrWhiteSpace(sourceEntity))
            {
                var bankName = sourceEntity.Trim();
                bank = await _context.Banks.FirstOrDefaultAsync(x => x.TenantId == tenant && x.Name == bankName, cancellationToken);
                if (bank == null)
                {
                    var code = new string(bankName.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
                    if (code.Length > 12) code = code[..12];
                    if (string.IsNullOrWhiteSpace(code)) code = "BANK";
                    var uniqueCode = $"{code}-{DateTime.UtcNow:HHmmss}";
                    bank = new Bank
                    {
                        TenantId = tenant,
                        Code = uniqueCode,
                        Name = bankName,
                        DefaultCurrency = currency.ToUpperInvariant(),
                        Active = true
                    };
                    _context.Banks.Add(bank);
                    await _context.SaveChangesAsync(cancellationToken);
                }
            }

            var batch = new PortfolioBatch
            {
                TenantId = tenant,
                BankId = bank?.Id,
                BatchCode = $"CART-{DateTime.UtcNow:yyyy}-{await _context.PortfolioBatches.CountAsync(cancellationToken) + 1:0000}",
                Name = name.Trim(),
                SourceEntity = sourceEntity.Trim(),
                Currency = currency.ToUpperInvariant(),
                CollectionType = collectionType,
                FileName = file.FileName,
                FileType = Path.GetExtension(file.FileName).TrimStart('.').ToLowerInvariant(),
                TotalRecords = preview.TotalRowsDetected,
                ValidRecords = preview.ValidRows,
                InvalidRecords = preview.InvalidRows,
                TotalDebtAmount = preview.TotalDebtAmount,
                ImportedBy = _currentUser.Username
            };

            _context.PortfolioBatches.Add(batch);
            await _context.SaveChangesAsync(cancellationToken);

            var existingClients = await _context.Clients
                .Where(c => c.TenantId == tenant && !c.IsDeleted)
                .ToDictionaryAsync(c => c.DocumentNumber.Trim().ToUpperInvariant(), cancellationToken);

            var existingAccountsByBank = bank != null
                ? await _context.PortfolioAccounts
                    .Where(a => a.TenantId == tenant && a.BankId == bank.Id && !a.IsDeleted)
                    .ToDictionaryAsync(a => a.ExternalAccountNumber.Trim().ToUpperInvariant(), cancellationToken)
                : new Dictionary<string, PortfolioAccount>();

            var seenAccountsInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var errorLogs = new List<object>();
            int createdRecords = 0, updatedRecords = 0, skippedDuplicates = 0;

            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var rowNum = i + 2;
                if (!IsValid(row))
                {
                    errorLogs.Add(new { row = rowNum, error = "Documento/cuenta, nombre del deudor y saldo válido son obligatorios." });
                    continue;
                }

                var doc = Get(row, "documentnumber", "documento", "cedula").Trim();
                var extAcc = Get(row, "externalaccountnumber", "cuenta", "tarjeta", "account").Trim();
                var debtorName = Get(row, "debtorname", "nombre", "cliente").Trim();
                var phone = Get(row, "phone", "telefono", "celular").Trim();
                var secPhone = Get(row, "secondaryphone", "telefonosecundario", "telefono2").Trim();
                var email = Get(row, "email", "correo").Trim();
                var address = Get(row, "address", "direccion").Trim();
                var productName = Get(row, "productname", "producto").Trim();
                var totalDebt = GetDebt(row);
                var dpd = int.TryParse(Get(row, "dayspastdue", "dias_atraso", "dpd"), out var d) ? d : 0;
                var preapprovedCard = Get(row, "tarjetapreaprobada", "preapprovedcard", "ofertatc").Trim();
                var preapprovedLimit = decimal.TryParse(Get(row, "limitepreaprobado", "preapprovedlimit"), NumberStyles.Any, CultureInfo.InvariantCulture, out var lim) ? lim : (decimal?)null;
                var hasPreapproved = !string.IsNullOrWhiteSpace(preapprovedCard) && !preapprovedCard.Equals("Ninguna", StringComparison.OrdinalIgnoreCase) && !preapprovedCard.Equals("No", StringComparison.OrdinalIgnoreCase);

                if (string.IsNullOrWhiteSpace(extAcc))
                    extAcc = $"ACC-{doc}-{rowNum}";

                if (!seenAccountsInFile.Add(extAcc))
                {
                    skippedDuplicates++;
                    errorLogs.Add(new { row = rowNum, account = extAcc, error = "Cuenta duplicada dentro del mismo archivo (omitida)." });
                    continue;
                }

                // 1. Upsert Client by (TenantId, DocumentNumber)
                Client? client = null;
                if (!string.IsNullOrWhiteSpace(doc))
                {
                    var docKey = doc.ToUpperInvariant();
                    if (!existingClients.TryGetValue(docKey, out client))
                    {
                        var safeEmail = string.IsNullOrWhiteSpace(email) ? $"{doc.Replace("-", "")}@sin-correo.local" : email;
                        if (await _context.Clients.AnyAsync(c => c.TenantId == tenant && c.Email == safeEmail, cancellationToken))
                            safeEmail = $"{doc.Replace("-", "")}.{rowNum}@sin-correo.local";

                        client = new Client
                        {
                            TenantId = tenant,
                            DocumentNumber = doc,
                            FullName = debtorName,
                            Phone = string.IsNullOrWhiteSpace(phone) ? "N/A" : phone,
                            Email = safeEmail,
                            Address = address,
                            RiskLevel = dpd >= 90 ? RiskLevel.High : dpd >= 30 ? RiskLevel.Medium : RiskLevel.Low,
                            HasPreapprovedCard = hasPreapproved,
                            PreapprovedCardName = hasPreapproved ? preapprovedCard : null,
                            PreapprovedLimit = hasPreapproved ? preapprovedLimit : null,
                            Active = true
                        };
                        _context.Clients.Add(client);
                        await _context.SaveChangesAsync(cancellationToken);
                        existingClients[docKey] = client;

                        if (!string.IsNullOrWhiteSpace(phone))
                        {
                            _context.ClientPhones.Add(new ClientPhone
                            {
                                TenantId = tenant,
                                ClientId = client.Id,
                                PhoneNumber = phone,
                                Type = PhoneType.Mobile,
                                Status = PhoneStatus.ActiveValidated,
                                IsPrimary = true,
                                IsWhatsAppEnabled = true,
                                Active = true
                            });
                        }
                        if (!string.IsNullOrWhiteSpace(secPhone))
                        {
                            _context.ClientPhones.Add(new ClientPhone
                            {
                                TenantId = tenant,
                                ClientId = client.Id,
                                PhoneNumber = secPhone,
                                Type = PhoneType.Home,
                                Status = PhoneStatus.ActiveValidated,
                                IsPrimary = false,
                                Active = true
                            });
                        }
                    }
                    else
                    {
                        if (hasPreapproved)
                        {
                            client.HasPreapprovedCard = true;
                            client.PreapprovedCardName = preapprovedCard;
                            client.PreapprovedLimit = preapprovedLimit ?? client.PreapprovedLimit;
                        }
                        if (!string.IsNullOrWhiteSpace(phone) && string.IsNullOrWhiteSpace(client.Phone))
                            client.Phone = phone;
                    }
                }

                // 2. Upsert PortfolioAccount by (TenantId, BankId, ExternalAccountNumber)
                var accKey = extAcc.ToUpperInvariant();
                if (existingAccountsByBank.TryGetValue(accKey, out var existingAcc))
                {
                    var prevDebt = existingAcc.TotalDebt;
                    var prevDpd = existingAcc.DaysPastDue;
                    existingAcc.TotalDebt = totalDebt;
                    existingAcc.DaysPastDue = dpd;
                    if (!string.IsNullOrWhiteSpace(phone)) existingAcc.Phone = phone;
                    if (!string.IsNullOrWhiteSpace(secPhone)) existingAcc.SecondaryPhone = secPhone;
                    if (!string.IsNullOrWhiteSpace(email)) existingAcc.Email = email;
                    if (!string.IsNullOrWhiteSpace(productName)) existingAcc.ProductName = productName;
                    if (client != null) existingAcc.ClientId = client.Id;
                    existingAcc.ExtraDataJson = JsonSerializer.Serialize(row);
                    updatedRecords++;
                    AddAudit(tenant, existingAcc.Id, "AccountUpsertUpdated", $"Deuda:{prevDebt:N2}/DPD:{prevDpd}", $"Deuda:{totalDebt:N2}/DPD:{dpd}", $"Actualizado desde carga {batch.BatchCode}");
                }
                else
                {
                    var newAcc = ToAccount(batch, row);
                    newAcc.ExternalAccountNumber = extAcc;
                    newAcc.BankId = bank?.Id;
                    newAcc.ClientId = client?.Id;
                    if (!string.IsNullOrWhiteSpace(secPhone)) newAcc.SecondaryPhone = secPhone;
                    if (!string.IsNullOrWhiteSpace(email)) newAcc.Email = email;
                    if (!string.IsNullOrWhiteSpace(address)) newAcc.Address = address;
                    batch.Accounts.Add(newAcc);
                    existingAccountsByBank[accKey] = newAcc;
                    createdRecords++;
                }
            }

            batch.CreatedRecords = createdRecords;
            batch.UpdatedRecords = updatedRecords;
            batch.SkippedDuplicates = skippedDuplicates;
            batch.ErrorLogsJson = errorLogs.Count > 0 ? JsonSerializer.Serialize(errorLogs) : null;

            await _context.SaveChangesAsync(cancellationToken);
            return Map(batch);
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
                    "new" => q.Where(x => x.LifecycleStatus == CaseLifecycleStatus.New),
                    "in_progress" => q.Where(x => x.LifecycleStatus == CaseLifecycleStatus.InProgress),
                    "managed" => q.Where(x => x.LifecycleStatus == CaseLifecycleStatus.Managed || (x.LastActionDate != null && x.LifecycleStatus == CaseLifecycleStatus.New)),
                    "completed" => q.Where(x => x.LifecycleStatus == CaseLifecycleStatus.Completed || x.Status == PortfolioAccountStatus.Paid),
                    "written_off" => q.Where(x => x.LifecycleStatus == CaseLifecycleStatus.WrittenOff),
                    "returned" => q.Where(x => x.LifecycleStatus == CaseLifecycleStatus.Returned),
                    "in_payment" => q.Where(x =>
                        x.LifecycleStatus != CaseLifecycleStatus.Completed &&
                        x.LifecycleStatus != CaseLifecycleStatus.Returned &&
                        x.Status != PortfolioAccountStatus.Paid &&
                        (x.Status == PortfolioAccountStatus.PaymentAgreement ||
                         x.Status == PortfolioAccountStatus.PromiseToPay ||
                         x.PaidAmount > 0m ||
                         x.PaymentPlans.Any(p => !p.IsDeleted && (p.Status == PaymentPlanStatus.Active || p.Status == PaymentPlanStatus.PendingApproval)))),
                    "overdue_promises" => q.Where(x => x.LifecycleStatus != CaseLifecycleStatus.Returned && x.Status != PortfolioAccountStatus.Paid && x.NextPromiseDate != null && x.NextPromiseDate < tomorrow),
                    "pending_today" => q.Where(x => x.LifecycleStatus != CaseLifecycleStatus.Returned && x.Status != PortfolioAccountStatus.Paid && (x.LastActionDate == null || x.LastActionDate < today)),
                    "promises" => q.Where(x => x.Status == PortfolioAccountStatus.PromiseToPay),
                    "uncontacted" => q.Where(x => x.LifecycleStatus == CaseLifecycleStatus.New && x.LastActionDate == null),
                    "paid" => q.Where(x => x.LifecycleStatus == CaseLifecycleStatus.Completed || x.Status == PortfolioAccountStatus.Paid),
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
            var newCount = await q.CountAsync(x => x.LifecycleStatus == CaseLifecycleStatus.New, cancellationToken);
            var inProgressCount = await q.CountAsync(x => x.LifecycleStatus == CaseLifecycleStatus.InProgress, cancellationToken);
            var managedCount = await q.CountAsync(x => x.LifecycleStatus == CaseLifecycleStatus.Managed, cancellationToken);
            var completedCount = await q.CountAsync(x => x.LifecycleStatus == CaseLifecycleStatus.Completed || x.Status == PortfolioAccountStatus.Paid, cancellationToken);
            var writtenOffCount = await q.CountAsync(x => x.LifecycleStatus == CaseLifecycleStatus.WrittenOff, cancellationToken);
            var returnedCount = await q.CountAsync(x => x.LifecycleStatus == CaseLifecycleStatus.Returned, cancellationToken);
            var maxDiscountPct = await GetCollectorMaxDiscountPercentageAsync(tenantId, cancellationToken);
            var pendingCount = await q.CountAsync(x => x.Status == PortfolioAccountStatus.Pending, cancellationToken);
            var contactedCount = await q.CountAsync(x => x.Status == PortfolioAccountStatus.Contacted, cancellationToken);
            var promiseToPayCount = await q.CountAsync(x => x.Status == PortfolioAccountStatus.PromiseToPay, cancellationToken);
            var paidCount = await q.CountAsync(x => x.Status == PortfolioAccountStatus.Paid, cancellationToken);
            var overduePromisesCount = await q.CountAsync(x => x.Status != PortfolioAccountStatus.Paid && x.NextPromiseDate != null && x.NextPromiseDate < today, cancellationToken);
            var promisesTodayCount = await q.CountAsync(x => x.Status != PortfolioAccountStatus.Paid && x.NextPromiseDate != null && x.NextPromiseDate >= today && x.NextPromiseDate < tomorrow, cancellationToken);
            var uncontactedCount = await q.CountAsync(x => x.Status == PortfolioAccountStatus.Pending && x.LastActionDate == null, cancellationToken);
            var attendedClientsCount = await q.CountAsync(x => x.LastActionDate != null || x.Status != PortfolioAccountStatus.Pending, cancellationToken);
            var inPaymentProcessCount = await q.CountAsync(x =>
                x.Status != PortfolioAccountStatus.Paid &&
                (x.Status == PortfolioAccountStatus.PaymentAgreement ||
                 x.Status == PortfolioAccountStatus.PromiseToPay ||
                 x.PaidAmount > 0m ||
                 x.PaymentPlans.Any(p => !p.IsDeleted && p.Status == PaymentPlanStatus.Active)), cancellationToken);
            var totalAssignedDebt = await q.SumAsync(x => (decimal?)x.TotalDebt, cancellationToken) ?? 0m;
            var paidFromPayments = await _context.PortfolioAccountPayments.AsNoTracking()
                .Where(p => p.TenantId == tenantId && !p.IsDeleted && !p.IsReversed && p.ReconciliationStatus == PaymentReconciliationStatus.Reconciled && p.PortfolioAccount.AssignedCollectorId == id)
                .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;
            var paidFromStatus = await q.Where(x => x.Status == PortfolioAccountStatus.Paid && x.PaidAmount == 0m).SumAsync(x => (decimal?)x.TotalDebt, cancellationToken) ?? 0m;
            var recoveredAmount = paidFromPayments + paidFromStatus;
            var actionsToday = await _context.PortfolioAccountActions.AsNoTracking().CountAsync(x => x.TenantId == tenantId && x.CreatedByUserId == id && x.ActionDate >= today && x.ActionDate < tomorrow, cancellationToken);
            var effectivenessRate = attendedClientsCount > 0
                ? Math.Round(((decimal)(paidCount + inPaymentProcessCount) / attendedClientsCount) * 100m, 1)
                : 0m;

            var upcomingInstallments = await _context.PortfolioPaymentPlanInstallments.AsNoTracking()
                .Where(i =>
                    i.TenantId == tenantId &&
                    !i.IsDeleted &&
                    i.Status != InstallmentStatus.Paid &&
                    i.DueDate < tomorrow &&
                    i.PaymentPlan.Status == PaymentPlanStatus.Active &&
                    i.PaymentPlan.PortfolioAccount.AssignedCollectorId == id)
                .OrderBy(i => i.DueDate)
                .Take(10)
                .Select(i => new UpcomingPlanInstallmentAlertDto
                {
                    InstallmentId = i.Id,
                    PaymentPlanId = i.PaymentPlanId,
                    PortfolioAccountId = i.PaymentPlan.PortfolioAccountId,
                    DebtorName = i.PaymentPlan.PortfolioAccount.DebtorName,
                    ExternalAccountNumber = i.PaymentPlan.PortfolioAccount.ExternalAccountNumber,
                    Currency = i.PaymentPlan.PortfolioAccount.PortfolioBatch.Currency,
                    InstallmentNumber = i.InstallmentNumber,
                    DueDate = i.DueDate,
                    ScheduledAmount = i.ScheduledAmount,
                    RemainingAmount = i.ScheduledAmount - i.PaidAmount,
                    IsOverdue = i.DueDate < today
                })
                .ToListAsync(cancellationToken);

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
                NewCount = newCount,
                InProgressCount = inProgressCount,
                ManagedCount = managedCount,
                CompletedCount = completedCount,
                WrittenOffCount = writtenOffCount,
                ReturnedCount = returnedCount,
                PendingCount = pendingCount,
                ContactedCount = contactedCount,
                PromiseToPayCount = promiseToPayCount,
                InPaymentProcessCount = inPaymentProcessCount,
                PaidCount = paidCount,
                OverduePromisesCount = overduePromisesCount,
                PromisesTodayCount = promisesTodayCount,
                UncontactedCount = uncontactedCount,
                EffectivenessRate = effectivenessRate,
                CollectorMaxDiscountPercentage = maxDiscountPct,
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
                SupervisorName = userTeam?.SupervisorName,
                UpcomingPlanInstallments = upcomingInstallments
            };
        }

        public async Task<MyPortfolioQueueDto> GetMyQueueAsync(int pageNumber, int pageSize, string? search, PortfolioAccountStatus? status = null, string? quickFilter = null, CancellationToken cancellationToken = default)
        {
            var summary = await GetMySummaryAsync(cancellationToken);
            var accounts = await GetMyAssignmentsAsync(pageNumber, pageSize, search, status, quickFilter, cancellationToken);
            return new MyPortfolioQueueDto { Summary = summary, Accounts = accounts };
        }
        public async Task<AssignPortfolioResponseDto> AssignAsync(int id, AssignPortfolioRequestDto request, CancellationToken cancellationToken = default)
        {
            if (request.CollectorIds.Count == 0)
                throw new BusinessException("PORT_001", "Debe indicar gestores.", HttpStatusCode.BadRequest);

            var tenantId = RequireTenant();
            var batch = await _context.PortfolioBatches
                .Include(x => x.Accounts)
                .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId, cancellationToken) ?? throw NotFound();

            var users = await _context.Users
                .Include(x => x.Role)
                .Where(x => request.CollectorIds.Contains(x.Id) && x.TenantId == tenantId && x.Active && !x.IsDeleted && x.Role.Name == AppRoles.Collector)
                .ToListAsync(cancellationToken);

            if (users.Count != request.CollectorIds.Count)
                throw new BusinessException("PORT_001", "Hay gestores inválidos.", HttpStatusCode.BadRequest);

            IEnumerable<PortfolioAccount> candidateAccounts = batch.Accounts.Where(x => x.Status != PortfolioAccountStatus.Paid);
            if (request.AccountIds is { Count: > 0 })
            {
                var selectedSet = request.AccountIds.ToHashSet();
                candidateAccounts = candidateAccounts.Where(x => selectedSet.Contains(x.Id));
            }
            else if (request.OnlyUnassigned)
            {
                candidateAccounts = candidateAccounts.Where(x => !x.AssignedCollectorId.HasValue);
            }

            var accounts = request.Strategy == SplitStrategy.BalancedByAmount
                ? candidateAccounts.OrderByDescending(x => x.TotalDebt).ToList()
                : candidateAccounts.OrderBy(x => x.Id).ToList();

            if (request.MaxAccountsToAssign.HasValue && request.MaxAccountsToAssign.Value > 0)
                accounts = accounts.Take(request.MaxAccountsToAssign.Value).ToList();

            var sums = users.ToDictionary(x => x.Id, _ => 0m);
            for (var i = 0; i < accounts.Count; i++)
            {
                var user = request.Strategy == SplitStrategy.EqualCount
                    ? users[i % users.Count]
                    : users.OrderBy(x => sums[x.Id]).First();
                accounts[i].AssignedCollectorId = user.Id;
                accounts[i].AssignedAt = DateTime.UtcNow;
                sums[user.Id] += accounts[i].TotalDebt;
            }

            if (accounts.Count > 0)
                batch.Status = PortfolioBatchStatus.Assigned;

            await _context.SaveChangesAsync(cancellationToken);
            return new()
            {
                BatchId = id,
                AssignedTotal = accounts.Count,
                Distribution = users.Select(x => new CollectorDistributionDto
                {
                    CollectorId = x.Id,
                    CollectorName = x.FullName,
                    CollectorUsername = x.Username,
                    AssignedAccounts = accounts.Count(a => a.AssignedCollectorId == x.Id),
                    AssignedDebt = sums[x.Id]
                }).ToList()
            };
        }

        public async Task<PortfolioAccountDto> ReassignAccountAsync(int accountId, int collectorId, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var collector = await _context.Users.Include(x => x.Role)
                .FirstOrDefaultAsync(x => x.Id == collectorId && x.TenantId == tenantId && x.Active && !x.IsDeleted && x.Role.Name == AppRoles.Collector, cancellationToken)
                ?? throw new BusinessException("PORT_001", "El gestor destino no es válido.", HttpStatusCode.BadRequest);

            var account = await _context.PortfolioAccounts
                .FirstOrDefaultAsync(x => x.Id == accountId && x.TenantId == tenantId, cancellationToken) ?? throw NotFound();

            var previousCollector = account.AssignedCollectorId?.ToString() ?? "Unassigned";
            account.AssignedCollectorId = collector.Id;
            account.AssignedAt = DateTime.UtcNow;
            AddAudit(tenantId, account.Id, "CaseReassigned", previousCollector, collector.Username, $"Caso reasignado al gestor {collector.FullName}.");
            await _context.SaveChangesAsync(cancellationToken);

            return await _context.PortfolioAccounts.AsNoTracking()
                .Where(x => x.Id == accountId)
                .Select(MapAccountExpression())
                .FirstAsync(cancellationToken);
        }

        public async Task<int> BulkReassignAccountsAsync(BulkReassignAccountsRequestDto request, CancellationToken cancellationToken = default)
        {
            if (request.AccountIds.Count == 0)
                throw new BusinessException("PORT_001", "Debe seleccionar al menos una cuenta.", HttpStatusCode.BadRequest);

            var tenantId = RequireTenant();
            var collector = await _context.Users.Include(x => x.Role)
                .FirstOrDefaultAsync(x => x.Id == request.CollectorId && x.TenantId == tenantId && x.Active && !x.IsDeleted && x.Role.Name == AppRoles.Collector, cancellationToken)
                ?? throw new BusinessException("PORT_001", "El gestor destino no es válido.", HttpStatusCode.BadRequest);

            var accounts = await _context.PortfolioAccounts
                .Where(x => request.AccountIds.Contains(x.Id) && x.TenantId == tenantId)
                .ToListAsync(cancellationToken);

            var now = DateTime.UtcNow;
            foreach (var acc in accounts)
            {
                var prev = acc.AssignedCollectorId?.ToString() ?? "Unassigned";
                acc.AssignedCollectorId = collector.Id;
                acc.AssignedAt = now;
                AddAudit(tenantId, acc.Id, "CaseReassigned", prev, collector.Username, $"Reasignación masiva al gestor {collector.FullName}.");
            }
            await _context.SaveChangesAsync(cancellationToken);
            return accounts.Count;
        }

        public async Task<PortfolioPaymentPlanDto?> GetPaymentPlanAsync(int accountId, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var account = await _context.PortfolioAccounts.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == accountId && x.TenantId == tenantId, cancellationToken) ?? throw NotFound();
            EnsureCollectorOwnsAccount(account);

            var plan = await _context.PortfolioPaymentPlans.AsNoTracking()
                .Include(x => x.Installments)
                .Include(x => x.PortfolioAccount).ThenInclude(a => a.PortfolioBatch)
                .Where(x => x.TenantId == tenantId && x.PortfolioAccountId == accountId && !x.IsDeleted && (x.Status == PaymentPlanStatus.Active || x.Status == PaymentPlanStatus.PendingApproval || x.Status == PaymentPlanStatus.Broken))
                .OrderByDescending(x => x.CreationDate)
                .FirstOrDefaultAsync(cancellationToken);

            if (plan == null) return null;
            return MapPlan(plan);
        }

        public async Task<PortfolioPaymentPlanDto> CreatePaymentPlanAsync(int accountId, CreatePaymentPlanRequestDto request, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var userId = RequireUser();
            var account = await _context.PortfolioAccounts
                .Include(x => x.PortfolioBatch)
                .FirstOrDefaultAsync(x => x.Id == accountId && x.TenantId == tenantId, cancellationToken) ?? throw NotFound();
            EnsureCollectorOwnsAccount(account);
            EnsureCaseNotReturnedForCollector(account);
            await _attendanceService.EnsureCollectorOperationalAsync(cancellationToken);

            if (request.AgreedTotalAmount <= 0)
                throw new BusinessException("PLAN_001", "El monto acordado debe ser mayor que cero.", HttpStatusCode.BadRequest);
            if (request.DownPaymentAmount < 0 || request.DownPaymentAmount >= request.AgreedTotalAmount)
                throw new BusinessException("PLAN_002", "El abono inicial debe ser mayor o igual a cero y menor que el monto acordado.", HttpStatusCode.BadRequest);
            if (request.InstallmentsCount < 1 || request.InstallmentsCount > 60)
                throw new BusinessException("PLAN_003", "El número de cuotas debe estar entre 1 y 60.", HttpStatusCode.BadRequest);
            if (request.FirstDueDate == default || request.FirstDueDate.Date < DateTime.UtcNow.Date)
                throw new BusinessException("PLAN_004", "La fecha del primer pago debe ser hoy o futura.", HttpStatusCode.BadRequest);

            var currentRemaining = Math.Max(0m, account.TotalDebt - account.PaidAmount);
            var referenceDebt = currentRemaining > 0 ? currentRemaining : account.TotalDebt;
            var discountAmount = Math.Max(0m, Math.Round(referenceDebt - request.AgreedTotalAmount, 2, MidpointRounding.AwayFromZero));
            var discountPct = referenceDebt > 0 ? Math.Round((discountAmount / referenceDebt) * 100m, 2, MidpointRounding.AwayFromZero) : 0m;
            var maxCollectorDiscount = await GetCollectorMaxDiscountPercentageAsync(tenantId, cancellationToken);
            var needsApproval = _currentUser.Role == AppRoles.Collector && discountPct > maxCollectorDiscount;

            var previousActive = await _context.PortfolioPaymentPlans
                .Where(x => x.TenantId == tenantId && x.PortfolioAccountId == accountId && !x.IsDeleted && (x.Status == PaymentPlanStatus.Active || x.Status == PaymentPlanStatus.PendingApproval))
                .ToListAsync(cancellationToken);
            foreach (var old in previousActive)
                old.Status = PaymentPlanStatus.Cancelled;

            var financeAmount = Math.Round(request.AgreedTotalAmount - request.DownPaymentAmount, 2, MidpointRounding.AwayFromZero);
            var baseInstallment = Math.Round(financeAmount / request.InstallmentsCount, 2, MidpointRounding.AwayFromZero);

            var plan = new PortfolioPaymentPlan
            {
                TenantId = tenantId,
                PortfolioAccountId = accountId,
                AgreedTotalAmount = Math.Round(request.AgreedTotalAmount, 2, MidpointRounding.AwayFromZero),
                DownPaymentAmount = Math.Round(request.DownPaymentAmount, 2, MidpointRounding.AwayFromZero),
                DiscountAmount = discountAmount,
                DiscountPercentage = discountPct,
                InstallmentsCount = request.InstallmentsCount,
                Frequency = request.Frequency,
                FirstDueDate = request.FirstDueDate.Date,
                Status = needsApproval ? PaymentPlanStatus.PendingApproval : PaymentPlanStatus.Active,
                ApprovedBy = needsApproval ? null : _currentUser.Username,
                ApprovedAt = needsApproval ? null : DateTime.UtcNow,
                Notes = request.Notes?.Trim(),
                CreatedByUserId = userId,
                Active = true
            };

            var remainingToDistribute = financeAmount;
            for (var i = 1; i <= request.InstallmentsCount; i++)
            {
                var dueDate = request.Frequency switch
                {
                    PaymentPlanFrequency.Weekly => request.FirstDueDate.Date.AddDays(7 * (i - 1)),
                    PaymentPlanFrequency.Biweekly => request.FirstDueDate.Date.AddDays(14 * (i - 1)),
                    _ => request.FirstDueDate.Date.AddMonths(i - 1)
                };
                var scheduled = i == request.InstallmentsCount ? remainingToDistribute : baseInstallment;
                remainingToDistribute = Math.Round(remainingToDistribute - scheduled, 2, MidpointRounding.AwayFromZero);

                plan.Installments.Add(new PortfolioPaymentPlanInstallment
                {
                    TenantId = tenantId,
                    InstallmentNumber = i,
                    DueDate = dueDate,
                    ScheduledAmount = scheduled,
                    PaidAmount = 0m,
                    Status = InstallmentStatus.Pending,
                    Active = true
                });
            }

            account.Status = PortfolioAccountStatus.PaymentAgreement;
            if (account.LifecycleStatus is CaseLifecycleStatus.New or CaseLifecycleStatus.InProgress)
                account.LifecycleStatus = CaseLifecycleStatus.Managed;
            account.LastActionDate = DateTime.UtcNow;
            account.NextPromiseDate = plan.FirstDueDate;
            account.NextPromiseAmount = plan.Installments.First().ScheduledAmount;
            if (account.PortfolioBatch.Status == PortfolioBatchStatus.Assigned)
                account.PortfolioBatch.Status = PortfolioBatchStatus.InProgress;

            _context.PortfolioPaymentPlans.Add(plan);
            AddAudit(tenantId, accountId, needsApproval ? "PaymentPlanPendingApproval" : "PaymentPlanCreated", null, $"{plan.InstallmentsCount}x ({plan.AgreedTotalAmount:N2}, desc {discountPct:N1}%)", needsApproval ? $"Descuento ({discountPct:N1}%) supera tope del gestor ({maxCollectorDiscount:N1}%). Pendiente de Supervisor." : "Plan de pago creado.");
            _context.PortfolioAccountActions.Add(new PortfolioAccountAction
            {
                TenantId = tenantId,
                PortfolioAccountId = accountId,
                ActionDate = DateTime.UtcNow,
                Channel = CollectionChannel.Call,
                Outcome = CollectionOutcome.Restructuring,
                ResultingStatus = PortfolioAccountStatus.PaymentAgreement,
                Notes = $"Plan de pago creado: {plan.InstallmentsCount} cuota(s) por total {plan.AgreedTotalAmount:N2}. {request.Notes}".Trim(),
                PromiseDate = plan.FirstDueDate,
                PromisedAmount = plan.Installments.First().ScheduledAmount,
                CreatedByUserId = userId
            });

            await _context.SaveChangesAsync(cancellationToken);
            return MapPlan(plan);
        }

        public async Task<IReadOnlyList<PortfolioAccountPaymentDto>> GetAccountPaymentsAsync(int accountId, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var account = await _context.PortfolioAccounts.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == accountId && x.TenantId == tenantId, cancellationToken) ?? throw NotFound();
            EnsureCollectorOwnsAccount(account);

            return await _context.PortfolioAccountPayments.AsNoTracking()
                .Where(x => x.TenantId == tenantId && x.PortfolioAccountId == accountId && !x.IsDeleted)
                .OrderByDescending(x => x.PaymentDate)
                .Select(x => new PortfolioAccountPaymentDto
                {
                    Id = x.Id,
                    PortfolioAccountId = x.PortfolioAccountId,
                    PaymentPlanId = x.PaymentPlanId,
                    ReceiptNumber = x.ReceiptNumber,
                    PaymentDate = x.PaymentDate,
                    Amount = x.Amount,
                    PaymentMethod = x.PaymentMethod,
                    ReferenceNumber = x.ReferenceNumber,
                    EvidenceFileName = x.EvidenceFileName,
                    EvidenceContentType = x.EvidenceContentType,
                    EvidenceDataBase64 = x.EvidenceDataBase64,
                    Notes = x.Notes,
                    IsReversed = x.IsReversed,
                    ReversalReason = x.ReversalReason,
                    ReversedAt = x.ReversedAt,
                    CreatedBy = x.CreateBy
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<PortfolioAccountPaymentDto> RegisterAccountPaymentAsync(int accountId, RegisterAccountPaymentRequestDto request, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var userId = RequireUser();
            if (request.Amount <= 0)
                throw new BusinessException("PAY_001", "El monto del abono debe ser mayor que cero.", HttpStatusCode.BadRequest);

            var account = await _context.PortfolioAccounts
                .Include(x => x.PortfolioBatch)
                .FirstOrDefaultAsync(x => x.Id == accountId && x.TenantId == tenantId, cancellationToken) ?? throw NotFound();
            EnsureCollectorOwnsAccount(account);
            EnsureCaseNotReturnedForCollector(account);
            await _attendanceService.EnsureCollectorOperationalAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(request.EvidenceDataBase64) && request.EvidenceDataBase64.Length > 7_000_000)
                throw new BusinessException("PAY_EVIDENCE_001", "El comprobante adjunto no debe exceder 5 MB.", HttpStatusCode.BadRequest);

            if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
            {
                var key = request.IdempotencyKey.Trim();
                var existing = await _context.PortfolioAccountPayments.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.IdempotencyKey == key && !x.IsDeleted, cancellationToken);
                if (existing != null)
                {
                    return new PortfolioAccountPaymentDto
                    {
                        Id = existing.Id,
                        PortfolioAccountId = existing.PortfolioAccountId,
                        PaymentPlanId = existing.PaymentPlanId,
                        ReceiptNumber = existing.ReceiptNumber,
                        PaymentDate = existing.PaymentDate,
                        Amount = existing.Amount,
                        PaymentMethod = existing.PaymentMethod,
                        ReferenceNumber = existing.ReferenceNumber,
                        Notes = existing.Notes,
                        IsReversed = existing.IsReversed,
                        ReversalReason = existing.ReversalReason,
                        ReversedAt = existing.ReversedAt,
                        CreatedBy = existing.CreateBy
                    };
                }
            }

            var activePlan = await _context.PortfolioPaymentPlans
                .Include(x => x.Installments)
                .Where(x => x.TenantId == tenantId && x.PortfolioAccountId == accountId && !x.IsDeleted && x.Status == PaymentPlanStatus.Active)
                .OrderByDescending(x => x.CreationDate)
                .FirstOrDefaultAsync(cancellationToken);

            var paymentAmount = Math.Round(request.Amount, 2, MidpointRounding.AwayFromZero);
            var paymentDate = request.PaymentDate ?? DateTime.UtcNow;
            var isSupervisorOrAdmin = _currentUser.Role is AppRoles.TenantAdmin or AppRoles.Supervisor or AppRoles.SuperAdmin;

            await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var seq = await _context.PortfolioAccountPayments.CountAsync(x => x.TenantId == tenantId, cancellationToken) + 1;
                var payment = new PortfolioAccountPayment
                {
                    TenantId = tenantId,
                    PortfolioAccountId = accountId,
                    PaymentPlanId = activePlan?.Id,
                    ReceiptNumber = $"CAR-PAG-{DateTime.UtcNow:yyyy}-{seq:00000}",
                    PaymentDate = paymentDate,
                    Amount = paymentAmount,
                    PaymentMethod = request.PaymentMethod,
                    ReferenceNumber = request.ReferenceNumber?.Trim(),
                    IdempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey) ? null : request.IdempotencyKey.Trim(),
                    EvidenceFileName = request.EvidenceFileName?.Trim(),
                    EvidenceContentType = request.EvidenceContentType?.Trim(),
                    EvidenceDataBase64 = request.EvidenceDataBase64,
                    Notes = request.Notes?.Trim(),
                    ReconciliationStatus = isSupervisorOrAdmin ? PaymentReconciliationStatus.Reconciled : PaymentReconciliationStatus.Reported,
                    ApprovedByUserId = isSupervisorOrAdmin ? userId : null,
                    ApprovedAt = isSupervisorOrAdmin ? DateTime.UtcNow : null,
                    CreatedByUserId = userId,
                    Active = true
                };

                _context.PortfolioAccountPayments.Add(payment);

                if (isSupervisorOrAdmin)
                {
                    ApplyReconciledPaymentToAccount(account, activePlan, paymentAmount, paymentDate);
                    AddAudit(tenantId, accountId, "PaymentReconciled", null, $"{payment.ReceiptNumber} ({paymentAmount:N2})", request.Notes ?? "Pago registrado y conciliado.");
                }
                else
                {
                    account.LastActionDate = DateTime.UtcNow;
                    AddAudit(tenantId, accountId, "PaymentReported", null, $"{payment.ReceiptNumber} ({paymentAmount:N2})", request.Notes ?? "Pago reportado por agente pendiente de conciliación.");
                }

                if (account.PortfolioBatch.Status == PortfolioBatchStatus.Assigned)
                    account.PortfolioBatch.Status = PortfolioBatchStatus.InProgress;

                await _context.SaveChangesAsync(cancellationToken);

                if (isSupervisorOrAdmin && await _context.PortfolioAccounts.Where(x => x.PortfolioBatchId == account.PortfolioBatchId).AllAsync(x => x.Status == PortfolioAccountStatus.Paid, cancellationToken))
                {
                    account.PortfolioBatch.Status = PortfolioBatchStatus.Completed;
                    await _context.SaveChangesAsync(cancellationToken);
                }

                await tx.CommitAsync(cancellationToken);
                return MapPayment(payment, account, _currentUser.Username);
            }
            catch
            {
                await tx.RollbackAsync(cancellationToken);
                throw;
            }
        }

        public async Task<IReadOnlyList<PortfolioAccountPaymentDto>> GetReportedPaymentsAsync(PaymentReconciliationStatus? status = null, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var targetStatus = status ?? PaymentReconciliationStatus.Reported;
            var items = await _context.PortfolioAccountPayments.AsNoTracking()
                .Include(x => x.PortfolioAccount)
                .Include(x => x.ApprovedByUser)
                .Where(x => x.TenantId == tenantId && !x.IsDeleted && !x.IsReversed && x.ReconciliationStatus == targetStatus)
                .OrderByDescending(x => x.PaymentDate)
                .Take(200)
                .ToListAsync(cancellationToken);

            return items.Select(x => MapPayment(x, x.PortfolioAccount, x.CreateBy, x.ApprovedByUser?.FullName)).ToList();
        }

        public async Task<PortfolioAccountPaymentDto> ReconcilePaymentAsync(int paymentId, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var userId = RequireUser();
            var payment = await _context.PortfolioAccountPayments
                .Include(x => x.PortfolioAccount).ThenInclude(a => a.PortfolioBatch)
                .FirstOrDefaultAsync(x => x.Id == paymentId && x.TenantId == tenantId && !x.IsDeleted, cancellationToken)
                ?? throw new BusinessException("PAY_404", "Pago no encontrado.", HttpStatusCode.NotFound);

            if (payment.ReconciliationStatus == PaymentReconciliationStatus.Reconciled)
                throw new BusinessException("PAY_REC_001", "Este pago ya fue conciliado.", HttpStatusCode.BadRequest);
            if (payment.IsReversed)
                throw new BusinessException("PAY_REC_002", "No se puede conciliar un pago reversado.", HttpStatusCode.BadRequest);

            var activePlan = payment.PaymentPlanId.HasValue
                ? await _context.PortfolioPaymentPlans.Include(p => p.Installments).FirstOrDefaultAsync(p => p.Id == payment.PaymentPlanId.Value && !p.IsDeleted, cancellationToken)
                : null;

            payment.ReconciliationStatus = PaymentReconciliationStatus.Reconciled;
            payment.ApprovedByUserId = userId;
            payment.ApprovedAt = DateTime.UtcNow;
            payment.RejectionReason = null;

            ApplyReconciledPaymentToAccount(payment.PortfolioAccount, activePlan, payment.Amount, payment.PaymentDate);
            AddAudit(tenantId, payment.PortfolioAccountId, "PaymentReconciled", nameof(PaymentReconciliationStatus.Reported), nameof(PaymentReconciliationStatus.Reconciled), $"Pago {payment.ReceiptNumber} conciliado por {_currentUser.Username}.");

            await _context.SaveChangesAsync(cancellationToken);
            return MapPayment(payment, payment.PortfolioAccount, payment.CreateBy, _currentUser.Username);
        }

        public async Task<PortfolioAccountPaymentDto> RejectReportedPaymentAsync(int paymentId, string reason, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(reason))
                throw new BusinessException("PAY_REJ_001", "El motivo de rechazo es obligatorio.", HttpStatusCode.BadRequest);

            var tenantId = RequireTenant();
            var userId = RequireUser();
            var payment = await _context.PortfolioAccountPayments
                .Include(x => x.PortfolioAccount)
                .FirstOrDefaultAsync(x => x.Id == paymentId && x.TenantId == tenantId && !x.IsDeleted, cancellationToken)
                ?? throw new BusinessException("PAY_404", "Pago no encontrado.", HttpStatusCode.NotFound);

            if (payment.ReconciliationStatus != PaymentReconciliationStatus.Reported)
                throw new BusinessException("PAY_REJ_002", "Solo se pueden rechazar pagos en estado Reportado.", HttpStatusCode.BadRequest);

            payment.ReconciliationStatus = PaymentReconciliationStatus.Rejected;
            payment.RejectionReason = reason.Trim();
            payment.ApprovedByUserId = userId;
            payment.ApprovedAt = DateTime.UtcNow;

            AddAudit(tenantId, payment.PortfolioAccountId, "PaymentRejected", nameof(PaymentReconciliationStatus.Reported), nameof(PaymentReconciliationStatus.Rejected), reason.Trim());
            await _context.SaveChangesAsync(cancellationToken);
            return MapPayment(payment, payment.PortfolioAccount, payment.CreateBy, _currentUser.Username);
        }

        public async Task<IReadOnlyList<PortfolioAccountDto>> GetEscalationsAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            return await _context.PortfolioAccounts.AsNoTracking()
                .Include(x => x.PortfolioBatch)
                .Include(x => x.AssignedCollector)
                .Where(x => x.TenantId == tenantId && !x.IsDeleted &&
                            (x.Status == PortfolioAccountStatus.RefusedToPay ||
                             x.Status == PortfolioAccountStatus.Returned ||
                             x.LifecycleStatus == CaseLifecycleStatus.Returned ||
                             x.Status == PortfolioAccountStatus.LegalEscalation))
                .OrderByDescending(x => x.EscalatedAt ?? x.ReturnedAt ?? x.LastActionDate ?? x.CreationDate)
                .Take(100)
                .Select(MapAccountExpression())
                .ToListAsync(cancellationToken);
        }

        private static void ApplyReconciledPaymentToAccount(PortfolioAccount account, PortfolioPaymentPlan? activePlan, decimal paymentAmount, DateTime paymentDate)
        {
            if (activePlan != null)
            {
                var remaining = paymentAmount;
                foreach (var inst in activePlan.Installments.OrderBy(i => i.InstallmentNumber))
                {
                    if (remaining <= 0) break;
                    var instPending = Math.Max(0m, inst.ScheduledAmount - inst.PaidAmount);
                    if (instPending <= 0) continue;

                    var applied = Math.Min(remaining, instPending);
                    inst.PaidAmount = Math.Round(inst.PaidAmount + applied, 2, MidpointRounding.AwayFromZero);
                    remaining = Math.Round(remaining - applied, 2, MidpointRounding.AwayFromZero);
                    if (inst.PaidAmount >= inst.ScheduledAmount)
                    {
                        inst.Status = InstallmentStatus.Paid;
                        inst.PaidDate = paymentDate;
                    }
                    else
                    {
                        inst.Status = InstallmentStatus.PartiallyPaid;
                    }
                }

                if (activePlan.Installments.All(i => i.Status == InstallmentStatus.Paid))
                {
                    activePlan.Status = PaymentPlanStatus.Completed;
                }
                else
                {
                    var nextInst = activePlan.Installments.Where(i => i.Status != InstallmentStatus.Paid).OrderBy(i => i.InstallmentNumber).FirstOrDefault();
                    account.NextPromiseDate = nextInst?.DueDate;
                    account.NextPromiseAmount = nextInst != null ? Math.Max(0m, nextInst.ScheduledAmount - nextInst.PaidAmount) : null;
                }
            }

            account.PaidAmount = Math.Round(account.PaidAmount + paymentAmount, 2, MidpointRounding.AwayFromZero);
            account.LastActionDate = DateTime.UtcNow;
            var targetTotal = activePlan != null ? activePlan.AgreedTotalAmount : account.TotalDebt;
            if (account.PaidAmount >= targetTotal || (activePlan != null && activePlan.Status == PaymentPlanStatus.Completed))
            {
                account.Status = PortfolioAccountStatus.Paid;
                account.LifecycleStatus = CaseLifecycleStatus.Completed;
                account.NextPromiseDate = null;
                account.NextPromiseAmount = null;
            }
            else
            {
                account.Status = PortfolioAccountStatus.PaymentAgreement;
                if (account.LifecycleStatus is CaseLifecycleStatus.New or CaseLifecycleStatus.InProgress)
                    account.LifecycleStatus = CaseLifecycleStatus.Managed;
            }
        }

        private static PortfolioAccountPaymentDto MapPayment(PortfolioAccountPayment payment, PortfolioAccount? account, string createdBy, string? approvedByName = null) => new()
        {
            Id = payment.Id,
            PortfolioAccountId = payment.PortfolioAccountId,
            DebtorName = account?.DebtorName,
            ExternalAccountNumber = account?.ExternalAccountNumber,
            PaymentPlanId = payment.PaymentPlanId,
            ReceiptNumber = payment.ReceiptNumber,
            PaymentDate = payment.PaymentDate,
            Amount = payment.Amount,
            PaymentMethod = payment.PaymentMethod,
            ReferenceNumber = payment.ReferenceNumber,
            EvidenceFileName = payment.EvidenceFileName,
            EvidenceContentType = payment.EvidenceContentType,
            EvidenceDataBase64 = payment.EvidenceDataBase64,
            Notes = payment.Notes,
            ReconciliationStatus = payment.ReconciliationStatus,
            ApprovedByUserId = payment.ApprovedByUserId,
            ApprovedByName = approvedByName,
            ApprovedAt = payment.ApprovedAt,
            RejectionReason = payment.RejectionReason,
            IsReversed = payment.IsReversed,
            ReversalReason = payment.ReversalReason,
            ReversedAt = payment.ReversedAt,
            CreatedBy = createdBy
        };

        public async Task<PortfolioAccountPaymentDto> ReverseAccountPaymentAsync(int paymentId, string reason, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(reason))
                throw new BusinessException("PAY_REV_001", "El motivo de reversión es obligatorio.", HttpStatusCode.BadRequest);

            var tenantId = RequireTenant();
            var payment = await _context.PortfolioAccountPayments
                .Include(x => x.PortfolioAccount)
                .FirstOrDefaultAsync(x => x.Id == paymentId && x.TenantId == tenantId && !x.IsDeleted, cancellationToken)
                ?? throw new BusinessException("PAY_404", "Pago de cartera no encontrado.", HttpStatusCode.NotFound);

            if (payment.IsReversed)
                throw new BusinessException("PAY_REV_002", "El pago ya fue reversado.", HttpStatusCode.BadRequest);

            await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                payment.IsReversed = true;
                payment.ReversalReason = reason.Trim();
                payment.ReversedAt = DateTime.UtcNow;

                var account = payment.PortfolioAccount;
                account.PaidAmount = Math.Max(0m, Math.Round(account.PaidAmount - payment.Amount, 2, MidpointRounding.AwayFromZero));

                if (payment.PaymentPlanId.HasValue)
                {
                    var plan = await _context.PortfolioPaymentPlans
                        .Include(x => x.Installments)
                        .FirstOrDefaultAsync(x => x.Id == payment.PaymentPlanId.Value && x.TenantId == tenantId, cancellationToken);
                    if (plan != null)
                    {
                        var toRevert = payment.Amount;
                        foreach (var inst in plan.Installments.OrderByDescending(i => i.InstallmentNumber))
                        {
                            if (toRevert <= 0) break;
                            if (inst.PaidAmount <= 0) continue;
                            var delta = Math.Min(toRevert, inst.PaidAmount);
                            inst.PaidAmount = Math.Round(inst.PaidAmount - delta, 2, MidpointRounding.AwayFromZero);
                            toRevert = Math.Round(toRevert - delta, 2, MidpointRounding.AwayFromZero);
                            inst.PaidDate = inst.PaidAmount >= inst.ScheduledAmount ? inst.PaidDate : null;
                            inst.Status = inst.PaidAmount <= 0
                                ? (inst.DueDate.Date < DateTime.UtcNow.Date ? InstallmentStatus.Overdue : InstallmentStatus.Pending)
                                : InstallmentStatus.PartiallyPaid;
                        }
                        if (plan.Status == PaymentPlanStatus.Completed && plan.Installments.Any(i => i.Status != InstallmentStatus.Paid))
                            plan.Status = PaymentPlanStatus.Active;
                    }
                }

                if (account.Status == PortfolioAccountStatus.Paid)
                    account.Status = account.PaidAmount > 0 ? PortfolioAccountStatus.PaymentAgreement : PortfolioAccountStatus.Contacted;
                if (account.LifecycleStatus == CaseLifecycleStatus.Completed)
                    account.LifecycleStatus = CaseLifecycleStatus.Managed;
                AddAudit(tenantId, account.Id, "PaymentReversed", payment.ReceiptNumber, "Reversed", reason.Trim());

                await _context.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);

                return new PortfolioAccountPaymentDto
                {
                    Id = payment.Id,
                    PortfolioAccountId = payment.PortfolioAccountId,
                    PaymentPlanId = payment.PaymentPlanId,
                    ReceiptNumber = payment.ReceiptNumber,
                    PaymentDate = payment.PaymentDate,
                    Amount = payment.Amount,
                    PaymentMethod = payment.PaymentMethod,
                    ReferenceNumber = payment.ReferenceNumber,
                    Notes = payment.Notes,
                    IsReversed = payment.IsReversed,
                    ReversalReason = payment.ReversalReason,
                    ReversedAt = payment.ReversedAt,
                    CreatedBy = payment.CreateBy
                };
            }
            catch
            {
                await tx.RollbackAsync(cancellationToken);
                throw;
            }
        }

        public async Task<PortfolioAccountDto> TransitionLifecycleStatusAsync(int accountId, TransitionCaseStatusRequestDto request, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var account = await _context.PortfolioAccounts
                .Include(x => x.PortfolioBatch)
                .FirstOrDefaultAsync(x => x.Id == accountId && x.TenantId == tenantId, cancellationToken) ?? throw NotFound();
            EnsureCollectorOwnsAccount(account);
            await _attendanceService.EnsureCollectorOperationalAsync(cancellationToken);

            var isAdmin = _currentUser.Role is AppRoles.TenantAdmin or AppRoles.SuperAdmin;
            var current = account.LifecycleStatus;
            var next = request.NewStatus;

            if (current == CaseLifecycleStatus.Returned)
                throw new BusinessException("CASE_RETURNED_LOCKED", "Un caso Devuelto (Returned) solo puede reabrirse mediante la acción exclusiva de Supervisor (/reopen).", HttpStatusCode.Forbidden);

            if (next == CaseLifecycleStatus.WrittenOff && !isAdmin)
                throw new BusinessException("AUTH_FORBIDDEN", "Solo un Supervisor o TenantAdmin puede marcar un caso como Castigado (WrittenOff).", HttpStatusCode.Forbidden);

            if (next == CaseLifecycleStatus.Returned && string.IsNullOrWhiteSpace(request.Reason))
                throw new BusinessException("CASE_REASON_REQUIRED", "Debe indicar el motivo para devolver el caso.", HttpStatusCode.BadRequest);

            account.LifecycleStatus = next;
            account.LastActionDate = DateTime.UtcNow;

            if (next == CaseLifecycleStatus.Returned)
            {
                account.ReturnedAt = DateTime.UtcNow;
                account.ReturnedReason = request.Reason?.Trim();
            }
            else if (next == CaseLifecycleStatus.Completed)
            {
                account.Status = PortfolioAccountStatus.Paid;
            }
            else if (next == CaseLifecycleStatus.WrittenOff)
            {
                account.Status = PortfolioAccountStatus.LegalEscalation;
            }

            AddAudit(tenantId, accountId, next == CaseLifecycleStatus.Returned ? "CaseReturned" : next == CaseLifecycleStatus.WrittenOff ? "CaseWrittenOff" : "CaseStatusChanged", current.ToString(), next.ToString(), request.Reason?.Trim() ?? $"Transición de estado a {next}.");
            await _context.SaveChangesAsync(cancellationToken);

            return await _context.PortfolioAccounts.AsNoTracking()
                .Where(x => x.Id == accountId)
                .Select(MapAccountExpression())
                .FirstAsync(cancellationToken);
        }

        public async Task<PortfolioAccountDto> ReopenCaseAsync(int accountId, ReopenCaseRequestDto request, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
                throw new BusinessException("CASE_REOPEN_REASON", "El motivo de reapertura es obligatorio.", HttpStatusCode.BadRequest);

            if (request.TargetStatus is not (CaseLifecycleStatus.New or CaseLifecycleStatus.InProgress))
                throw new BusinessException("CASE_REOPEN_TARGET", "Un caso devuelto solo puede reabrirse a estado New o InProgress.", HttpStatusCode.BadRequest);

            var tenantId = RequireTenant();
            var account = await _context.PortfolioAccounts
                .FirstOrDefaultAsync(x => x.Id == accountId && x.TenantId == tenantId, cancellationToken) ?? throw NotFound();

            if (account.LifecycleStatus != CaseLifecycleStatus.Returned)
                throw new BusinessException("CASE_NOT_RETURNED", "Solo los casos en estado Devuelto (Returned) requieren reapertura.", HttpStatusCode.BadRequest);

            var prev = account.LifecycleStatus.ToString();
            account.LifecycleStatus = request.TargetStatus;
            account.ReopenedAt = DateTime.UtcNow;
            account.ReopenedBy = _currentUser.Username;
            account.ReopenReason = request.Reason.Trim();

            AddAudit(tenantId, accountId, "CaseReopened", prev, request.TargetStatus.ToString(), request.Reason.Trim());
            await _context.SaveChangesAsync(cancellationToken);

            return await _context.PortfolioAccounts.AsNoTracking()
                .Where(x => x.Id == accountId)
                .Select(MapAccountExpression())
                .FirstAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<PortfolioPaymentPlanDto>> GetPendingApprovalsAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var plans = await _context.PortfolioPaymentPlans.AsNoTracking()
                .Include(x => x.Installments)
                .Include(x => x.PortfolioAccount).ThenInclude(a => a.PortfolioBatch)
                .Where(x => x.TenantId == tenantId && !x.IsDeleted && x.Status == PaymentPlanStatus.PendingApproval)
                .OrderByDescending(x => x.CreationDate)
                .ToListAsync(cancellationToken);

            return plans.Select(MapPlan).ToList();
        }

        public async Task<PortfolioPaymentPlanDto> ApprovePaymentPlanAsync(int planId, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var plan = await _context.PortfolioPaymentPlans
                .Include(x => x.Installments)
                .Include(x => x.PortfolioAccount).ThenInclude(a => a.PortfolioBatch)
                .FirstOrDefaultAsync(x => x.Id == planId && x.TenantId == tenantId && !x.IsDeleted, cancellationToken)
                ?? throw new BusinessException("PLAN_404", "Plan de pago no encontrado.", HttpStatusCode.NotFound);

            if (plan.Status != PaymentPlanStatus.PendingApproval)
                throw new BusinessException("PLAN_STATE", "El plan no está pendiente de aprobación.", HttpStatusCode.BadRequest);

            plan.Status = PaymentPlanStatus.Active;
            plan.ApprovedBy = _currentUser.Username;
            plan.ApprovedAt = DateTime.UtcNow;
            plan.PortfolioAccount.Status = PortfolioAccountStatus.PaymentAgreement;
            AddAudit(tenantId, plan.PortfolioAccountId, "PaymentPlanApproved", nameof(PaymentPlanStatus.PendingApproval), nameof(PaymentPlanStatus.Active), $"Plan #{plan.Id} aprobado (descuento {plan.DiscountPercentage:N1}%).");
            await _context.SaveChangesAsync(cancellationToken);
            return MapPlan(plan);
        }

        public async Task<PortfolioPaymentPlanDto> RejectPaymentPlanAsync(int planId, string reason, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(reason))
                throw new BusinessException("PLAN_REJECT_REASON", "El motivo de rechazo es obligatorio.", HttpStatusCode.BadRequest);

            var tenantId = RequireTenant();
            var plan = await _context.PortfolioPaymentPlans
                .Include(x => x.Installments)
                .Include(x => x.PortfolioAccount).ThenInclude(a => a.PortfolioBatch)
                .FirstOrDefaultAsync(x => x.Id == planId && x.TenantId == tenantId && !x.IsDeleted, cancellationToken)
                ?? throw new BusinessException("PLAN_404", "Plan de pago no encontrado.", HttpStatusCode.NotFound);

            if (plan.Status != PaymentPlanStatus.PendingApproval)
                throw new BusinessException("PLAN_STATE", "El plan no está pendiente de aprobación.", HttpStatusCode.BadRequest);

            plan.Status = PaymentPlanStatus.Cancelled;
            plan.RejectionReason = reason.Trim();
            AddAudit(tenantId, plan.PortfolioAccountId, "PaymentPlanRejected", nameof(PaymentPlanStatus.PendingApproval), nameof(PaymentPlanStatus.Cancelled), reason.Trim());
            await _context.SaveChangesAsync(cancellationToken);
            return MapPlan(plan);
        }

        public async Task<IReadOnlyList<PortfolioAuditLogDto>> GetAuditLogsAsync(int take = 50, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var limit = Math.Clamp(take, 1, 200);
            return await _context.PortfolioAuditLogs.AsNoTracking()
                .Include(x => x.PortfolioAccount)
                .Where(x => x.TenantId == tenantId && !x.IsDeleted)
                .OrderByDescending(x => x.PerformedAt)
                .Take(limit)
                .Select(x => new PortfolioAuditLogDto
                {
                    Id = x.Id,
                    PortfolioAccountId = x.PortfolioAccountId,
                    DebtorName = x.PortfolioAccount != null ? x.PortfolioAccount.DebtorName : null,
                    ActionType = x.ActionType,
                    PreviousValue = x.PreviousValue,
                    NewValue = x.NewValue,
                    Reason = x.Reason,
                    PerformedBy = x.PerformedBy,
                    PerformedAt = x.PerformedAt
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<StaleCaseAlertDto>> GetStaleCasesAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var thresholdSetting = await _context.SystemSettings.AsNoTracking()
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Key == "StaleCaseThresholdDays" && x.Active && !x.IsDeleted, cancellationToken);
            var thresholdDays = thresholdSetting != null && int.TryParse(thresholdSetting.Value, out var d) && d > 0 ? d : 7;
            var cutoff = DateTime.UtcNow.Date.AddDays(-thresholdDays);
            var today = DateTime.UtcNow.Date;

            var stale = await _context.PortfolioAccounts.AsNoTracking()
                .Include(x => x.AssignedCollector)
                .Include(x => x.PortfolioBatch)
                .Where(x =>
                    x.TenantId == tenantId &&
                    x.AssignedCollectorId != null &&
                    x.LifecycleStatus != CaseLifecycleStatus.Completed &&
                    x.LifecycleStatus != CaseLifecycleStatus.WrittenOff &&
                    x.LifecycleStatus != CaseLifecycleStatus.Returned &&
                    x.Status != PortfolioAccountStatus.Paid &&
                    ((x.LastActionDate != null && x.LastActionDate < cutoff) || (x.LastActionDate == null && x.AssignedAt != null && x.AssignedAt < cutoff)))
                .OrderBy(x => x.LastActionDate ?? x.AssignedAt)
                .Take(25)
                .ToListAsync(cancellationToken);

            return stale.Select(x => new StaleCaseAlertDto
            {
                PortfolioAccountId = x.Id,
                DebtorName = x.DebtorName,
                ExternalAccountNumber = x.ExternalAccountNumber,
                AssignedCollectorName = x.AssignedCollector?.FullName,
                RemainingBalance = Math.Max(0m, x.TotalDebt - x.PaidAmount),
                Currency = x.PortfolioBatch.Currency,
                LastActionDate = x.LastActionDate,
                DaysWithoutContact = (today - (x.LastActionDate ?? x.AssignedAt ?? x.CreationDate).Date).Days,
                LifecycleStatus = x.LifecycleStatus
            }).ToList();
        }

        private async Task<decimal> GetCollectorMaxDiscountPercentageAsync(int tenantId, CancellationToken cancellationToken)
        {
            var setting = await _context.SystemSettings.AsNoTracking()
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Key == "CollectorMaxDiscountPercentage" && x.Active && !x.IsDeleted, cancellationToken);
            return setting != null && decimal.TryParse(setting.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var pct) && pct >= 0 ? pct : 15m;
        }

        private void AddAudit(int tenantId, int? accountId, string actionType, string? prev, string? next, string reason)
        {
            _context.PortfolioAuditLogs.Add(new PortfolioAuditLog
            {
                TenantId = tenantId,
                PortfolioAccountId = accountId,
                ActionType = actionType,
                PreviousValue = prev,
                NewValue = next,
                Reason = string.IsNullOrWhiteSpace(reason) ? actionType : reason,
                PerformedBy = string.IsNullOrWhiteSpace(_currentUser.Username) ? "system" : _currentUser.Username,
                PerformedAt = DateTime.UtcNow
            });
        }

        private void EnsureCollectorOwnsAccount(PortfolioAccount account)
        {
            if (_currentUser.Role == AppRoles.Collector && account.AssignedCollectorId != RequireUser())
                throw new BusinessException("AUTH_FORBIDDEN", "La cuenta no está asignada al gestor.", HttpStatusCode.Forbidden);
        }

        private void EnsureCaseNotReturnedForCollector(PortfolioAccount account)
        {
            if (account.LifecycleStatus == CaseLifecycleStatus.Returned && _currentUser.Role == AppRoles.Collector)
                throw new BusinessException("CASE_RETURNED_LOCKED", "Este caso está en estado Devuelto (Returned) y solo un Supervisor puede reabrirlo.", HttpStatusCode.Forbidden);
        }

        private static PortfolioPaymentPlanDto MapPlan(PortfolioPaymentPlan plan)
        {
            var today = DateTime.UtcNow.Date;
            return new PortfolioPaymentPlanDto
            {
                Id = plan.Id,
                PortfolioAccountId = plan.PortfolioAccountId,
                DebtorName = plan.PortfolioAccount?.DebtorName ?? string.Empty,
                ExternalAccountNumber = plan.PortfolioAccount?.ExternalAccountNumber ?? string.Empty,
                Currency = plan.PortfolioAccount?.PortfolioBatch?.Currency ?? "DOP",
                AgreedTotalAmount = plan.AgreedTotalAmount,
                DownPaymentAmount = plan.DownPaymentAmount,
                DiscountAmount = plan.DiscountAmount,
                DiscountPercentage = plan.DiscountPercentage,
                InstallmentsCount = plan.InstallmentsCount,
                Frequency = plan.Frequency,
                FirstDueDate = plan.FirstDueDate,
                Status = plan.Status,
                ApprovedBy = plan.ApprovedBy,
                ApprovedAt = plan.ApprovedAt,
                RejectionReason = plan.RejectionReason,
                Notes = plan.Notes,
                CreationDate = plan.CreationDate,
                CreatedBy = plan.CreateBy,
                Installments = plan.Installments
                    .OrderBy(i => i.InstallmentNumber)
                    .Select(i => new PortfolioPaymentPlanInstallmentDto
                    {
                        Id = i.Id,
                        InstallmentNumber = i.InstallmentNumber,
                        DueDate = i.DueDate,
                        ScheduledAmount = i.ScheduledAmount,
                        PaidAmount = i.PaidAmount,
                        RemainingAmount = Math.Max(0m, i.ScheduledAmount - i.PaidAmount),
                        PaidDate = i.PaidDate,
                        Status = i.Status != InstallmentStatus.Paid && i.DueDate.Date < today
                            ? InstallmentStatus.Overdue
                            : i.Status
                    })
                    .ToList()
            };
        }
        public async Task<PortfolioAccountActionDto> AddActionAsync(int accountId, LogAccountActionRequestDto request, CancellationToken cancellationToken = default)
        {
            var tenantId = RequireTenant();
            var account = await _context.PortfolioAccounts.Include(x => x.PortfolioBatch).FirstOrDefaultAsync(x => x.Id == accountId && x.TenantId == tenantId, cancellationToken) ?? throw NotFound();
            EnsureCollectorOwnsAccount(account);
            EnsureCaseNotReturnedForCollector(account);
            await _attendanceService.EnsureCollectorOperationalAsync(cancellationToken);

            // Business Rule: Paid (PAGO) or Returned (DEVUELTO) cases block new promises/collection actions unless reopened by Supervisor/Admin
            if (account.Status == PortfolioAccountStatus.Paid || account.Status == PortfolioAccountStatus.Returned || account.LifecycleStatus == CaseLifecycleStatus.Returned)
                throw new BusinessException("CASE_LOCKED", "El caso está en estado PAGO o DEVUELTO y no admite nuevas gestiones o promesas hasta ser reabierto por un Supervisor.", HttpStatusCode.BadRequest);

            Disposition? disposition = null;
            if (request.DispositionId.HasValue)
            {
                disposition = await _context.Dispositions.Include(d => d.Category)
                    .FirstOrDefaultAsync(d => d.Id == request.DispositionId.Value && d.TenantId == tenantId && !d.IsDeleted, cancellationToken)
                    ?? throw new BusinessException("DISP_404", "Tipificación no encontrada.", HttpStatusCode.BadRequest);

                if (disposition.RequiresCallbackDate && !request.CallbackScheduledAt.HasValue)
                    throw new BusinessException("COLL_CALLBACK_REQUIRED", "Esta tipificación exige una fecha y hora de callback.", HttpStatusCode.BadRequest);

                if (disposition.RequiresPromiseAmountAndDate && (!request.PromiseDate.HasValue || !request.PromisedAmount.HasValue || request.PromisedAmount <= 0))
                    throw new BusinessException("COLL_PROMISE_REQUIRED", "Esta tipificación exige fecha y monto positivo de promesa de pago.", HttpStatusCode.BadRequest);
            }

            if (request.Outcome == CollectionOutcome.PromiseToPay && (!request.PromiseDate.HasValue || request.PromiseDate <= DateTime.UtcNow))
                throw new BusinessException("COLL_001", "La fecha de promesa debe ser futura.", HttpStatusCode.BadRequest);
            if (request.Outcome == CollectionOutcome.PromiseToPay && (!request.PromisedAmount.HasValue || request.PromisedAmount <= 0))
                throw new BusinessException("COLL_002", "El monto prometido debe ser positivo.", HttpStatusCode.BadRequest);

            // Business Rule: RefusedToPay (NEGADO_A_PAGO) requires mandatory observation/reason and goes to Supervisor escalations inbox
            if (request.NewStatus == PortfolioAccountStatus.RefusedToPay)
            {
                if (string.IsNullOrWhiteSpace(request.Notes))
                    throw new BusinessException("COLL_REFUSAL_REASON", "Para marcar un caso como Negado a Pago es obligatorio registrar el motivo u observación.", HttpStatusCode.BadRequest);
                account.RefusalReason = request.Notes.Trim();
                account.EscalatedAt = DateTime.UtcNow;
            }

            var phoneStatus = request.PhoneStatusAtAction;
            if (!phoneStatus.HasValue && !string.IsNullOrWhiteSpace(request.PhoneUsed) && account.ClientId.HasValue)
            {
                var trimmedPhone = request.PhoneUsed.Trim();
                phoneStatus = await _context.ClientPhones.AsNoTracking()
                    .Where(p => p.TenantId == tenantId && p.ClientId == account.ClientId.Value && p.PhoneNumber == trimmedPhone && !p.IsDeleted)
                    .Select(p => (PhoneStatus?)p.Status)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            var prevStatus = account.Status.ToString();
            var action = new PortfolioAccountAction
            {
                TenantId = account.TenantId,
                PortfolioAccountId = accountId,
                ActionDate = DateTime.UtcNow,
                Channel = request.Channel,
                Outcome = request.Outcome,
                ResultingStatus = request.NewStatus,
                PhoneUsed = request.PhoneUsed?.Trim(),
                PhoneStatusAtAction = phoneStatus,
                CallDurationSeconds = request.CallDurationSeconds,
                DispositionCategoryId = disposition?.CategoryId ?? request.DispositionCategoryId,
                DispositionId = disposition?.Id ?? request.DispositionId,
                CallbackScheduledAt = request.CallbackScheduledAt,
                Notes = request.Notes?.Trim() ?? string.Empty,
                PromiseDate = request.PromiseDate,
                PromisedAmount = request.PromisedAmount,
                CreatedByUserId = RequireUser()
            };

            account.Status = request.NewStatus;
            if (request.NewStatus == PortfolioAccountStatus.Paid)
                account.LifecycleStatus = CaseLifecycleStatus.Completed;
            else if (request.NewStatus == PortfolioAccountStatus.Returned)
            {
                account.LifecycleStatus = CaseLifecycleStatus.Returned;
                account.ReturnedAt = DateTime.UtcNow;
                account.ReturnedReason = request.Notes?.Trim();
            }
            else if (account.LifecycleStatus is CaseLifecycleStatus.New or CaseLifecycleStatus.InProgress)
                account.LifecycleStatus = CaseLifecycleStatus.Managed;

            account.LastActionDate = action.ActionDate;
            account.NextCallbackDate = request.CallbackScheduledAt ?? account.NextCallbackDate;
            account.LastDispositionId = action.DispositionId ?? account.LastDispositionId;
            if (request.PromiseDate.HasValue) account.NextPromiseDate = request.PromiseDate;
            if (request.PromisedAmount.HasValue) account.NextPromiseAmount = request.PromisedAmount;

            if (account.PortfolioBatch.Status == PortfolioBatchStatus.Assigned)
                account.PortfolioBatch.Status = PortfolioBatchStatus.InProgress;

            _context.PortfolioAccountActions.Add(action);
            if (prevStatus != request.NewStatus.ToString())
                AddAudit(tenantId, accountId, request.NewStatus == PortfolioAccountStatus.RefusedToPay ? "CaseEscalatedRefusal" : "CaseStatusChanged", prevStatus, request.NewStatus.ToString(), action.Notes);

            await _context.SaveChangesAsync(cancellationToken);

            if (await _context.PortfolioAccounts.Where(x => x.PortfolioBatchId == account.PortfolioBatchId).AllAsync(x => x.Status == PortfolioAccountStatus.Paid, cancellationToken))
            {
                account.PortfolioBatch.Status = PortfolioBatchStatus.Completed;
                await _context.SaveChangesAsync(cancellationToken);
            }

            return new PortfolioAccountActionDto
            {
                Id = action.Id,
                PortfolioAccountId = accountId,
                ActionDate = action.ActionDate,
                Channel = action.Channel,
                Outcome = action.Outcome,
                ResultingStatus = action.ResultingStatus,
                PhoneUsed = action.PhoneUsed,
                DispositionCategoryId = action.DispositionCategoryId,
                DispositionCategoryName = disposition?.Category?.Name,
                DispositionId = action.DispositionId,
                DispositionName = disposition?.Name,
                CallbackScheduledAt = action.CallbackScheduledAt,
                Notes = action.Notes,
                PromiseDate = action.PromiseDate,
                PromisedAmount = action.PromisedAmount,
                CreatedBy = _currentUser.Username
            };
        }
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
        private static decimal GetDebtValue(PortfolioAccount x) => x.TotalDebt; private static PortfolioBatchDto Map(PortfolioBatch x) => new() { Id = x.Id, BankId = x.BankId, BatchCode = x.BatchCode, Name = x.Name, SourceEntity = x.SourceEntity, Currency = x.Currency, CollectionType = x.CollectionType, FileName = x.FileName, FileType = x.FileType, TotalRecords = x.TotalRecords, ValidRecords = x.ValidRecords, InvalidRecords = x.InvalidRecords, CreatedRecords = x.CreatedRecords, UpdatedRecords = x.UpdatedRecords, SkippedDuplicates = x.SkippedDuplicates, ErrorLogsJson = x.ErrorLogsJson, AssignedRecords = x.Accounts.Count(a => a.AssignedCollectorId.HasValue), UnassignedRecords = x.Accounts.Count(a => !a.AssignedCollectorId.HasValue), TotalDebtAmount = x.TotalDebtAmount, Status = x.Status, ImportedBy = x.ImportedBy, CreationDate = x.CreationDate }; private static System.Linq.Expressions.Expression<Func<PortfolioAccount, PortfolioAccountDto>> MapAccountExpression() => x => new PortfolioAccountDto { Id = x.Id, PortfolioBatchId = x.PortfolioBatchId, BankId = x.BankId, ClientId = x.ClientId, BatchCode = x.PortfolioBatch.BatchCode, BatchName = x.PortfolioBatch.Name, SourceEntity = x.PortfolioBatch.SourceEntity, Currency = x.PortfolioBatch.Currency, CollectionType = x.PortfolioBatch.CollectionType, ExternalAccountNumber = x.ExternalAccountNumber, DocumentNumber = x.DocumentNumber, DebtorName = x.DebtorName, Phone = x.Phone, SecondaryPhone = x.SecondaryPhone, Email = x.Email, Address = x.Address, ProductName = x.ProductName, PrincipalBalance = x.PrincipalBalance, InterestBalance = x.InterestBalance, LateFeeBalance = x.LateFeeBalance, TotalDebt = x.TotalDebt, PaidAmount = x.PaidAmount, RemainingBalance = x.TotalDebt - x.PaidAmount > 0 ? x.TotalDebt - x.PaidAmount : 0, DaysPastDue = x.DaysPastDue, Status = x.Status, LifecycleStatus = x.LifecycleStatus, ReturnedAt = x.ReturnedAt, ReturnedReason = x.ReturnedReason, RefusalReason = x.RefusalReason, EscalatedAt = x.EscalatedAt, ReopenedAt = x.ReopenedAt, ReopenedBy = x.ReopenedBy, ReopenReason = x.ReopenReason, AssignedCollectorId = x.AssignedCollectorId, AssignedCollectorName = x.AssignedCollector != null ? x.AssignedCollector.FullName : null, AssignedAt = x.AssignedAt, LastActionDate = x.LastActionDate, NextCallbackDate = x.NextCallbackDate, NextPromiseDate = x.NextPromiseDate, NextPromiseAmount = x.NextPromiseAmount, HasActivePaymentPlan = x.PaymentPlans.Any(p => !p.IsDeleted && p.Status == PaymentPlanStatus.Active), NextPlanDueDate = x.PaymentPlans.Where(p => !p.IsDeleted && p.Status == PaymentPlanStatus.Active).SelectMany(p => p.Installments).Where(i => i.Status != InstallmentStatus.Paid).OrderBy(i => i.InstallmentNumber).Select(i => (DateTime?)i.DueDate).FirstOrDefault(), NextPlanInstallmentAmount = x.PaymentPlans.Where(p => !p.IsDeleted && p.Status == PaymentPlanStatus.Active).SelectMany(p => p.Installments).Where(i => i.Status != InstallmentStatus.Paid).OrderBy(i => i.InstallmentNumber).Select(i => (decimal?)(i.ScheduledAmount - i.PaidAmount)).FirstOrDefault(), Notes = x.Notes }; private int RequireTenant() => _currentUser.TenantId ?? throw new BusinessException("TENANT_CONTEXT_REQUIRED", "El tenant activo es obligatorio.", HttpStatusCode.Forbidden); private int RequireUser() => _currentUser.UserId ?? throw new BusinessException("AUTH_REQUIRED", "El usuario autenticado es obligatorio.", HttpStatusCode.Unauthorized); private static BusinessException NotFound() => new("PORT_404", "Cartera o cuenta no encontrada.", HttpStatusCode.NotFound);
    }
}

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
                    "managed" => q.Where(x => x.LastActionDate != null || x.Status != PortfolioAccountStatus.Pending),
                    "in_payment" => q.Where(x =>
                        x.Status != PortfolioAccountStatus.Paid &&
                        (x.Status == PortfolioAccountStatus.PaymentAgreement ||
                         x.Status == PortfolioAccountStatus.PromiseToPay ||
                         x.PaidAmount > 0m ||
                         x.PaymentPlans.Any(p => !p.IsDeleted && p.Status == PaymentPlanStatus.Active))),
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
            var inPaymentProcessCount = await q.CountAsync(x =>
                x.Status != PortfolioAccountStatus.Paid &&
                (x.Status == PortfolioAccountStatus.PaymentAgreement ||
                 x.Status == PortfolioAccountStatus.PromiseToPay ||
                 x.PaidAmount > 0m ||
                 x.PaymentPlans.Any(p => !p.IsDeleted && p.Status == PaymentPlanStatus.Active)), cancellationToken);
            var totalAssignedDebt = await q.SumAsync(x => (decimal?)x.TotalDebt, cancellationToken) ?? 0m;
            var paidFromPayments = await _context.PortfolioAccountPayments.AsNoTracking()
                .Where(p => p.TenantId == tenantId && !p.IsDeleted && !p.IsReversed && p.PortfolioAccount.AssignedCollectorId == id)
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
                PendingCount = pendingCount,
                ContactedCount = contactedCount,
                PromiseToPayCount = promiseToPayCount,
                InPaymentProcessCount = inPaymentProcessCount,
                PaidCount = paidCount,
                OverduePromisesCount = overduePromisesCount,
                PromisesTodayCount = promisesTodayCount,
                UncontactedCount = uncontactedCount,
                EffectivenessRate = effectivenessRate,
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

            account.AssignedCollectorId = collector.Id;
            account.AssignedAt = DateTime.UtcNow;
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
                acc.AssignedCollectorId = collector.Id;
                acc.AssignedAt = now;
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
                .Where(x => x.TenantId == tenantId && x.PortfolioAccountId == accountId && !x.IsDeleted && x.Status == PaymentPlanStatus.Active)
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

            if (request.AgreedTotalAmount <= 0)
                throw new BusinessException("PLAN_001", "El monto acordado debe ser mayor que cero.", HttpStatusCode.BadRequest);
            if (request.DownPaymentAmount < 0 || request.DownPaymentAmount >= request.AgreedTotalAmount)
                throw new BusinessException("PLAN_002", "El abono inicial debe ser mayor o igual a cero y menor que el monto acordado.", HttpStatusCode.BadRequest);
            if (request.InstallmentsCount < 1 || request.InstallmentsCount > 60)
                throw new BusinessException("PLAN_003", "El número de cuotas debe estar entre 1 y 60.", HttpStatusCode.BadRequest);
            if (request.FirstDueDate == default || request.FirstDueDate.Date < DateTime.UtcNow.Date)
                throw new BusinessException("PLAN_004", "La fecha del primer pago debe ser hoy o futura.", HttpStatusCode.BadRequest);

            var previousActive = await _context.PortfolioPaymentPlans
                .Where(x => x.TenantId == tenantId && x.PortfolioAccountId == accountId && !x.IsDeleted && x.Status == PaymentPlanStatus.Active)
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
                InstallmentsCount = request.InstallmentsCount,
                Frequency = request.Frequency,
                FirstDueDate = request.FirstDueDate.Date,
                Status = PaymentPlanStatus.Active,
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
            account.LastActionDate = DateTime.UtcNow;
            account.NextPromiseDate = plan.FirstDueDate;
            account.NextPromiseAmount = plan.Installments.First().ScheduledAmount;
            if (account.PortfolioBatch.Status == PortfolioBatchStatus.Assigned)
                account.PortfolioBatch.Status = PortfolioBatchStatus.InProgress;

            _context.PortfolioPaymentPlans.Add(plan);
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
                    Notes = request.Notes?.Trim(),
                    CreatedByUserId = userId,
                    Active = true
                };

                _context.PortfolioAccountPayments.Add(payment);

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
                    account.NextPromiseDate = null;
                    account.NextPromiseAmount = null;
                }
                else
                {
                    account.Status = PortfolioAccountStatus.PaymentAgreement;
                }

                if (account.PortfolioBatch.Status == PortfolioBatchStatus.Assigned)
                    account.PortfolioBatch.Status = PortfolioBatchStatus.InProgress;

                await _context.SaveChangesAsync(cancellationToken);

                if (await _context.PortfolioAccounts.Where(x => x.PortfolioBatchId == account.PortfolioBatchId).AllAsync(x => x.Status == PortfolioAccountStatus.Paid, cancellationToken))
                {
                    account.PortfolioBatch.Status = PortfolioBatchStatus.Completed;
                    await _context.SaveChangesAsync(cancellationToken);
                }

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
                    CreatedBy = _currentUser.Username
                };
            }
            catch
            {
                await tx.RollbackAsync(cancellationToken);
                throw;
            }
        }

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

        private void EnsureCollectorOwnsAccount(PortfolioAccount account)
        {
            if (_currentUser.Role == AppRoles.Collector && account.AssignedCollectorId != RequireUser())
                throw new BusinessException("AUTH_FORBIDDEN", "La cuenta no está asignada al gestor.", HttpStatusCode.Forbidden);
        }

        private static PortfolioPaymentPlanDto MapPlan(PortfolioPaymentPlan plan)
        {
            var today = DateTime.UtcNow.Date;
            return new PortfolioPaymentPlanDto
            {
                Id = plan.Id,
                PortfolioAccountId = plan.PortfolioAccountId,
                AgreedTotalAmount = plan.AgreedTotalAmount,
                DownPaymentAmount = plan.DownPaymentAmount,
                InstallmentsCount = plan.InstallmentsCount,
                Frequency = plan.Frequency,
                FirstDueDate = plan.FirstDueDate,
                Status = plan.Status,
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
        private static decimal GetDebtValue(PortfolioAccount x) => x.TotalDebt; private static PortfolioBatchDto Map(PortfolioBatch x) => new() { Id = x.Id, BatchCode = x.BatchCode, Name = x.Name, SourceEntity = x.SourceEntity, Currency = x.Currency, CollectionType = x.CollectionType, FileName = x.FileName, FileType = x.FileType, TotalRecords = x.TotalRecords, ValidRecords = x.ValidRecords, InvalidRecords = x.InvalidRecords, AssignedRecords = x.Accounts.Count(a => a.AssignedCollectorId.HasValue), UnassignedRecords = x.Accounts.Count(a => !a.AssignedCollectorId.HasValue), TotalDebtAmount = x.TotalDebtAmount, Status = x.Status, ImportedBy = x.ImportedBy, CreationDate = x.CreationDate }; private static System.Linq.Expressions.Expression<Func<PortfolioAccount, PortfolioAccountDto>> MapAccountExpression() => x => new PortfolioAccountDto { Id = x.Id, PortfolioBatchId = x.PortfolioBatchId, BatchCode = x.PortfolioBatch.BatchCode, BatchName = x.PortfolioBatch.Name, SourceEntity = x.PortfolioBatch.SourceEntity, Currency = x.PortfolioBatch.Currency, CollectionType = x.PortfolioBatch.CollectionType, ExternalAccountNumber = x.ExternalAccountNumber, DocumentNumber = x.DocumentNumber, DebtorName = x.DebtorName, Phone = x.Phone, SecondaryPhone = x.SecondaryPhone, Email = x.Email, Address = x.Address, ProductName = x.ProductName, PrincipalBalance = x.PrincipalBalance, InterestBalance = x.InterestBalance, LateFeeBalance = x.LateFeeBalance, TotalDebt = x.TotalDebt, PaidAmount = x.PaidAmount, RemainingBalance = x.TotalDebt - x.PaidAmount > 0 ? x.TotalDebt - x.PaidAmount : 0, DaysPastDue = x.DaysPastDue, Status = x.Status, AssignedCollectorId = x.AssignedCollectorId, AssignedCollectorName = x.AssignedCollector != null ? x.AssignedCollector.FullName : null, AssignedAt = x.AssignedAt, LastActionDate = x.LastActionDate, NextPromiseDate = x.NextPromiseDate, NextPromiseAmount = x.NextPromiseAmount, HasActivePaymentPlan = x.PaymentPlans.Any(p => !p.IsDeleted && p.Status == PaymentPlanStatus.Active), NextPlanDueDate = x.PaymentPlans.Where(p => !p.IsDeleted && p.Status == PaymentPlanStatus.Active).SelectMany(p => p.Installments).Where(i => i.Status != InstallmentStatus.Paid).OrderBy(i => i.InstallmentNumber).Select(i => (DateTime?)i.DueDate).FirstOrDefault(), NextPlanInstallmentAmount = x.PaymentPlans.Where(p => !p.IsDeleted && p.Status == PaymentPlanStatus.Active).SelectMany(p => p.Installments).Where(i => i.Status != InstallmentStatus.Paid).OrderBy(i => i.InstallmentNumber).Select(i => (decimal?)(i.ScheduledAmount - i.PaidAmount)).FirstOrDefault(), Notes = x.Notes }; private int RequireTenant() => _currentUser.TenantId ?? throw new BusinessException("TENANT_CONTEXT_REQUIRED", "El tenant activo es obligatorio.", HttpStatusCode.Forbidden); private int RequireUser() => _currentUser.UserId ?? throw new BusinessException("AUTH_REQUIRED", "El usuario autenticado es obligatorio.", HttpStatusCode.Unauthorized); private static BusinessException NotFound() => new("PORT_404", "Cartera o cuenta no encontrada.", HttpStatusCode.NotFound);
    }
}

using CreditFlow.Common.Enums;
using CreditFlow.Common.Helpers;
using CreditFlow.DataAccess;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CreditFlow.BussinesLogic.Workers
{
    public class OverdueInstallmentWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<OverdueInstallmentWorker> _logger;

        public OverdueInstallmentWorker(IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<OverdueInstallmentWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var intervalMinutes = _configuration.GetValue<int?>("Workers:OverdueInstallmentsIntervalMinutes") ?? 1440;
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(1, intervalMinutes)));
            do
            {
                try { await ProcessAsync(stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
                catch (Exception exception) { _logger.LogError(exception, "Error ejecutando el worker de mora."); }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }

        private async Task ProcessAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CreditFlowDbContext>();
            context.AllowCrossTenantOperations = true;
            var today = DateTime.UtcNow.Date;
            var installments = await context.Installments
                .IgnoreQueryFilters()
                .Include(x => x.Loan)
                .ThenInclude(x => x.Tenant)
                .Where(x => !x.IsDeleted && x.Status != InstallmentStatus.Paid && x.DueDate.Date < today && x.Loan != null && x.Loan.Tenant.IsActive)
                .ToListAsync(cancellationToken);
            var loans = new HashSet<int>();
            var clients = new Dictionary<int, int>();

            foreach (var installment in installments)
            {
                var overdueDays = Math.Max(1, (today - installment.DueDate.Date).Days);
                var pendingBase = Math.Max(0, installment.PrincipalAmount + installment.InterestAmount - installment.AmountPaid);
                installment.LateFeeAmount = CalculationHelper.CalculateLateFee(pendingBase, installment.Loan.LateFeeRate, overdueDays);
                installment.Status = InstallmentStatus.Overdue;
                installment.Loan.Status = LoanStatus.Overdue;
                loans.Add(installment.LoanId);
                clients[installment.Loan.ClientId] = clients.TryGetValue(installment.Loan.ClientId, out var current) ? Math.Max(current, overdueDays) : overdueDays;
            }

            if (loans.Count > 0)
            {
                var clientIds = clients.Keys.ToList();
                var clientEntities = await context.Clients.IgnoreQueryFilters().Where(x => clientIds.Contains(x.Id)).ToListAsync(cancellationToken);
                foreach (var client in clientEntities)
                {
                    var days = clients[client.Id];
                    client.RiskLevel = days > 90 ? RiskLevel.Blocked : days > 30 ? RiskLevel.High : client.RiskLevel;
                }
                await context.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Worker de mora: {Installments} cuotas y {Loans} préstamos actualizados.", installments.Count, loans.Count);
            }

            await ProcessPortfolioPaymentPlansAsync(context, today, cancellationToken);
        }

        private async Task ProcessPortfolioPaymentPlansAsync(CreditFlowDbContext context, DateTime today, CancellationToken cancellationToken)
        {
            var graceSettings = await context.SystemSettings.IgnoreQueryFilters()
                .Where(x => x.Key == "PaymentPlanGraceDays" && x.Active && !x.IsDeleted)
                .ToDictionaryAsync(x => x.TenantId, x => int.TryParse(x.Value, out var d) && d >= 0 ? d : 3, cancellationToken);

            var activePlans = await context.PortfolioPaymentPlans.IgnoreQueryFilters()
                .Include(x => x.Installments)
                .Include(x => x.PortfolioAccount)
                .Include(x => x.Tenant)
                .Where(x => !x.IsDeleted && x.Status == PaymentPlanStatus.Active && x.Tenant.IsActive)
                .ToListAsync(cancellationToken);

            var brokenPlans = 0;
            var remindersCreated = 0;
            var upcomingHorizon = today.AddDays(2);

            foreach (var plan in activePlans)
            {
                var graceDays = graceSettings.TryGetValue(plan.TenantId, out var g) ? g : 3;
                var shouldBreak = false;
                DateTime? earliestOverdue = null;

                foreach (var inst in plan.Installments.Where(i => !i.IsDeleted && i.Status != InstallmentStatus.Paid))
                {
                    if (inst.DueDate.Date < today)
                    {
                        inst.Status = InstallmentStatus.Overdue;
                        var overdueDays = (today - inst.DueDate.Date).Days;
                        if (overdueDays > graceDays)
                        {
                            shouldBreak = true;
                            earliestOverdue = earliestOverdue == null || inst.DueDate < earliestOverdue ? inst.DueDate : earliestOverdue;
                        }
                    }
                    else if (inst.DueDate.Date <= upcomingHorizon)
                    {
                        var messageKey = $"Recordatorio cuota #{inst.InstallmentNumber} del acuerdo #{plan.Id} ({plan.PortfolioAccount.DebtorName}) vence el {inst.DueDate:yyyy-MM-dd}.";
                        var alreadyNotified = await context.NotificationLogs.IgnoreQueryFilters()
                            .AnyAsync(n => n.TenantId == plan.TenantId && n.CreationDate >= today && n.Message == messageKey, cancellationToken);
                        if (!alreadyNotified)
                        {
                            context.NotificationLogs.Add(new CreditFlow.Domain.Entities.NotificationLog
                            {
                                TenantId = plan.TenantId,
                                Channel = CollectionChannel.WhatsApp,
                                Recipient = string.IsNullOrWhiteSpace(plan.PortfolioAccount.Phone) ? plan.PortfolioAccount.DebtorName : plan.PortfolioAccount.Phone,
                                Subject = "Recordatorio preventivo de cuota de acuerdo",
                                Message = messageKey,
                                Status = "Queued",
                                Active = true
                            });
                            remindersCreated++;
                        }
                    }
                }

                if (shouldBreak)
                {
                    plan.Status = PaymentPlanStatus.Broken;
                    if (plan.PortfolioAccount != null)
                    {
                        plan.PortfolioAccount.NextPromiseDate = earliestOverdue ?? today.AddDays(-1);
                        if (plan.PortfolioAccount.LifecycleStatus != CaseLifecycleStatus.Returned &&
                            plan.PortfolioAccount.LifecycleStatus != CaseLifecycleStatus.WrittenOff &&
                            plan.PortfolioAccount.LifecycleStatus != CaseLifecycleStatus.Completed)
                        {
                            plan.PortfolioAccount.LifecycleStatus = CaseLifecycleStatus.InProgress;
                        }
                    }
                    context.PortfolioAuditLogs.Add(new CreditFlow.Domain.Entities.PortfolioAuditLog
                    {
                        TenantId = plan.TenantId,
                        PortfolioAccountId = plan.PortfolioAccountId,
                        ActionType = "PaymentPlanBroken",
                        PreviousValue = nameof(PaymentPlanStatus.Active),
                        NewValue = nameof(PaymentPlanStatus.Broken),
                        Reason = $"Acuerdo marcado como incumplido automáticamente tras superar {graceDays} día(s) de tolerancia.",
                        PerformedBy = "OverdueInstallmentWorker",
                        PerformedAt = DateTime.UtcNow
                    });
                    brokenPlans++;
                }
            }

            if (brokenPlans > 0 || remindersCreated > 0 || activePlans.Count > 0)
            {
                await context.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Worker de acuerdos: {Broken} acuerdos marcados Broken, {Reminders} recordatorios preventivos generados.", brokenPlans, remindersCreated);
            }
        }
    }
}

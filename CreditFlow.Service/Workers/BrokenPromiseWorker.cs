using CreditFlow.Common.Enums;
using CreditFlow.DataAccess;
using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CreditFlow.BussinesLogic.Workers
{
    public class BrokenPromiseWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<BrokenPromiseWorker> _logger;

        public BrokenPromiseWorker(IServiceScopeFactory scopeFactory, ILogger<BrokenPromiseWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessBrokenPromisesAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error en BrokenPromiseWorker.");
                }

                await Task.Delay(TimeSpan.FromHours(6), stoppingToken);
            }
        }

        private async Task ProcessBrokenPromisesAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<CreditFlowDbContext>();
            db.AllowCrossTenantOperations = true;

            var cutoff = DateTime.UtcNow.Date;
            var expiredPromises = await db.PortfolioAccounts.IgnoreQueryFilters()
                .Where(a => !a.IsDeleted &&
                            a.Status == PortfolioAccountStatus.PromiseToPay &&
                            a.NextPromiseDate != null &&
                            a.NextPromiseDate < cutoff)
                .ToListAsync(ct);

            foreach (var acc in expiredPromises)
            {
                var hasReconciledPayment = await db.PortfolioAccountPayments.IgnoreQueryFilters()
                    .AnyAsync(p => !p.IsDeleted && !p.IsReversed &&
                                   p.PortfolioAccountId == acc.Id &&
                                   p.ReconciliationStatus == PaymentReconciliationStatus.Reconciled &&
                                   p.PaymentDate >= acc.NextPromiseDate.Value.AddDays(-2), ct);

                if (hasReconciledPayment) continue;

                acc.Status = PortfolioAccountStatus.Pending;
                acc.NextCallbackDate = DateTime.UtcNow;
                db.PortfolioAuditLogs.Add(new PortfolioAuditLog
                {
                    TenantId = acc.TenantId,
                    PortfolioAccountId = acc.Id,
                    EntityType = "PortfolioAccount",
                    EntityId = acc.Id,
                    ActionType = "PromiseBrokenAuto",
                    PreviousValue = nameof(PortfolioAccountStatus.PromiseToPay),
                    NewValue = nameof(PortfolioAccountStatus.Pending),
                    Reason = $"Promesa vencida del {acc.NextPromiseDate:yyyy-MM-dd} sin pago conciliado. Re-priorizada en Mi Día.",
                    PerformedBy = "BrokenPromiseWorker",
                    PerformedAt = DateTime.UtcNow
                });
            }

            if (expiredPromises.Count > 0)
            {
                await db.SaveChangesAsync(ct);
                _logger.LogInformation("BrokenPromiseWorker procesó {Count} cuentas con promesas vencidas.", expiredPromises.Count);
            }
        }
    }
}

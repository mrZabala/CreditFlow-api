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

            if (loans.Count == 0) return;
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
    }
}

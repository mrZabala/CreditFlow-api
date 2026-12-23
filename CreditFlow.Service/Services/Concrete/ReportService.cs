using CreditFlow.BussinesLogic.Dtos.Reports;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Enums;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Services;
using CreditFlow.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class ReportService : IReportService
    {
        private readonly CreditFlowDbContext _context;
        private readonly ICurrentUserService _currentUser;

        public ReportService(CreditFlowDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<PortfolioSummaryDto> GetPortfolioSummaryAsync(CancellationToken cancellationToken = default)
        {
            var loans = await _context.Loans.AsNoTracking().Where(x => !x.IsDeleted).ToListAsync(cancellationToken);
            var collected = await _context.Payments.AsNoTracking().Where(x => !x.IsDeleted && !x.IsReversed).SumAsync(x => (decimal?)x.TotalPaid, cancellationToken) ?? 0;
            return new PortfolioSummaryDto
            {
                TotalCapitalPlaced = loans.Sum(x => x.PrincipalAmount),
                CurrentOutstandingBalance = loans.Where(x => x.Status != LoanStatus.Overdue && x.Status != LoanStatus.Paid).Sum(x => x.RemainingBalance),
                TotalOverdue = loans.Where(x => x.Status == LoanStatus.Overdue).Sum(x => x.RemainingBalance),
                TotalCollected = collected,
                ActiveLoans = loans.Count(x => x.Status != LoanStatus.Paid && x.Status != LoanStatus.WrittenOff),
                PaidLoans = loans.Count(x => x.Status == LoanStatus.Paid),
                OverdueLoans = loans.Count(x => x.Status == LoanStatus.Overdue)
            };
        }

        public async Task<IReadOnlyList<AgingBucketDto>> GetAgingAsync(CancellationToken cancellationToken = default)
        {
            var today = DateTime.UtcNow.Date;
            var installments = await _context.Installments.AsNoTracking()
                .Where(x => !x.IsDeleted && x.Status != InstallmentStatus.Paid)
                .Select(x => new { x.LoanId, x.DueDate, Balance = x.TotalDue - x.AmountPaid })
                .ToListAsync(cancellationToken);
            var buckets = new[] { "Current", "1-30 días", "31-60 días", "61-90 días", "+90 días" }
                .Select(x => new AgingBucketDto { Bucket = x }).ToList();
            foreach (var item in installments)
            {
                var days = (today - item.DueDate.Date).Days;
                var bucket = days <= 0 ? buckets[0] : days <= 30 ? buckets[1] : days <= 60 ? buckets[2] : days <= 90 ? buckets[3] : buckets[4];
                bucket.Balance += Math.Max(0, item.Balance);
                bucket.LoanCount++;
            }
            return buckets;
        }

        public async Task<IReadOnlyList<CollectorPerformanceDto>> GetCollectorPerformanceAsync(CancellationToken cancellationToken = default)
        {
            var query = _context.CollectionActions.AsNoTracking()
                .Include(x => x.Loan)
                .Where(x => !x.IsDeleted);
            if (_currentUser.Role == AppRoles.Collector)
                query = query.Where(x => x.CreateBy == _currentUser.Username);
            var actions = await query.ToListAsync(cancellationToken);
            return actions.GroupBy(x => x.CreateBy ?? "SYSTEM").Select(group =>
            {
                var promises = group.Where(x => x.Outcome == CollectionOutcome.PromiseToPay).ToList();
                var fulfilled = promises.Count(x => x.Loan != null && x.Loan.RemainingBalance <= 0);
                return new CollectorPerformanceDto
                {
                    Collector = group.Key,
                    Actions = group.Count(),
                    PromisesToPay = promises.Count,
                    FulfilledPromises = fulfilled,
                    FulfillmentPercentage = promises.Count == 0 ? 0 : Math.Round(fulfilled * 100m / promises.Count, 2)
                };
            }).OrderByDescending(x => x.Actions).ToList();
        }
    }
}

using CreditFlow.DataAccess.Repositories.Abstract;
using CreditFlow.Domain.Entities;
using CreditFlow.Common.Enums;
using Microsoft.EntityFrameworkCore;

namespace CreditFlow.DataAccess.Repositories.Concrete
{
    public class CollectionActionRepository : BaseRepository<CollectionAction>, ICollectionActionRepository
    {
        public CollectionActionRepository(CreditFlowDbContext context) : base(context) { }

        public async Task<IReadOnlyList<CollectionAction>> GetByLoanIdAsync(int loanId, CancellationToken cancellationToken = default)
        {
            return await Set
                .AsNoTracking()
                .Where(x => !x.IsDeleted && x.LoanId == loanId)
                .OrderByDescending(x => x.CreationDate)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<CollectionAction>> GetPendingPromisesAsync(DateTime asOfDate, CancellationToken cancellationToken = default)
        {
            return await Set
                .AsNoTracking()
                .Include(x => x.Loan)
                .Where(x => !x.IsDeleted
                    && x.Outcome == CollectionOutcome.PromiseToPay
                    && x.PromiseDate.HasValue
                    && x.PromiseDate.Value < asOfDate
                    && x.Loan != null
                    && !x.Loan.IsDeleted
                    && x.Loan.RemainingBalance > 0)
                .OrderBy(x => x.PromiseDate)
                .ToListAsync(cancellationToken);
        }
    }
}

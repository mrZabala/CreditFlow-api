using CreditFlow.Domain.Entities;

namespace CreditFlow.DataAccess.Repositories.Abstract
{
    public interface ICollectionActionRepository : IBaseRepository<CollectionAction>
    {
        Task<IReadOnlyList<CollectionAction>> GetByLoanIdAsync(int loanId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<CollectionAction>> GetPendingPromisesAsync(DateTime asOfDate, CancellationToken cancellationToken = default);
    }
}

using CreditFlow.Domain.Entities;

namespace CreditFlow.DataAccess.Repositories.Abstract
{
    public interface IInstallmentRepository : IBaseRepository<Installment>
    {
        Task<IReadOnlyList<Installment>> GetPendingByLoanIdAsync(int loanId, CancellationToken cancellationToken = default);
    }
}

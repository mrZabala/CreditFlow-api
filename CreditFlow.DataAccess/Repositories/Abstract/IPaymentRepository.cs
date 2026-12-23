using CreditFlow.Domain.Entities;
using CreditFlow.Common.Models;

namespace CreditFlow.DataAccess.Repositories.Abstract
{
    public interface IPaymentRepository : IBaseRepository<Payment>
    {
        Task<IReadOnlyList<Payment>> GetByLoanIdAsync(int loanId, CancellationToken cancellationToken = default);
        Task<Payment?> GetByIdWithAllocationsAsync(int id, CancellationToken cancellationToken = default);
        Task<Payment?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);
        Task<int> GetNextSequenceNumberAsync(CancellationToken cancellationToken = default);
        Task<(IReadOnlyList<Payment> Items, int TotalCount)> GetPagedAsync(PagedRequestDto request, CancellationToken cancellationToken = default);
    }
}

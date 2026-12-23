using CreditFlow.Domain.Entities;
using CreditFlow.Common.Enums;
using CreditFlow.Common.Models;

namespace CreditFlow.DataAccess.Repositories.Abstract
{
    public interface ILoanRepository : IBaseRepository<Loan>
    {
        Task<Loan?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<Loan>> GetByClientIdAsync(int clientId, CancellationToken cancellationToken = default);
        Task<int> GetNextSequenceNumberAsync(CancellationToken cancellationToken = default);
        Task<(IReadOnlyList<Loan> Items, int TotalCount)> GetPagedAsync(PagedRequestDto request, LoanStatus? status = null, int? clientId = null, CancellationToken cancellationToken = default);
    }
}

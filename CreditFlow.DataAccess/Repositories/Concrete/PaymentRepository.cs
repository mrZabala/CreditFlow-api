using CreditFlow.DataAccess.Repositories.Abstract;
using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using CreditFlow.Common.Models;

namespace CreditFlow.DataAccess.Repositories.Concrete
{
    public class PaymentRepository : BaseRepository<Payment>, IPaymentRepository
    {
        public PaymentRepository(CreditFlowDbContext context) : base(context) { }

        public async Task<IReadOnlyList<Payment>> GetByLoanIdAsync(int loanId, CancellationToken cancellationToken = default)
        {
            return await Set
                .AsNoTracking()
                .Include(x => x.Allocations)
                    .ThenInclude(x => x.Installment)
                .Where(x => !x.IsDeleted && x.LoanId == loanId)
                .OrderByDescending(x => x.PaymentDate)
                .ToListAsync(cancellationToken);
        }

        public async Task<(IReadOnlyList<Payment> Items, int TotalCount)> GetPagedAsync(PagedRequestDto request, CancellationToken cancellationToken = default)
        {
            request.Normalize();
            var query = Set.AsNoTracking().Where(x => !x.IsDeleted);
            if (!string.IsNullOrWhiteSpace(request.Search)) query = query.Where(x => x.ReceiptNumber.Contains(request.Search) || x.ReferenceNumber.Contains(request.Search));
            var total = await query.CountAsync(cancellationToken);
            query = request.SortDescending ? query.OrderByDescending(x => x.PaymentDate) : query.OrderBy(x => x.PaymentDate);
            var items = await query.Skip((request.PageNumber - 1) * request.PageSize).Take(request.PageSize).ToListAsync(cancellationToken);
            return (items, total);
        }

        public Task<Payment?> GetByIdWithAllocationsAsync(int id, CancellationToken cancellationToken = default)
        {
            return Set
                .Include(x => x.Allocations)
                    .ThenInclude(x => x.Installment)
                .Include(x => x.Loan)
                .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        }

        public Task<Payment?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default)
        {
            return Set.AsNoTracking()
                .Include(x => x.Allocations)
                    .ThenInclude(x => x.Installment)
                .FirstOrDefaultAsync(x => !x.IsDeleted && x.IdempotencyKey == idempotencyKey, cancellationToken);
        }

        public async Task<int> GetNextSequenceNumberAsync(CancellationToken cancellationToken = default)
        {
            var lastNumber = await Set
                .Where(x => !x.IsDeleted && (x.ReceiptNumber.StartsWith("PAG-") || x.ReceiptNumber.StartsWith("REC-")))
                .Select(x => x.ReceiptNumber.Substring(4))
                .OrderByDescending(x => x)
                .FirstOrDefaultAsync(cancellationToken);

            return int.TryParse(lastNumber, out var sequence) ? sequence + 1 : 1;
        }
    }
}

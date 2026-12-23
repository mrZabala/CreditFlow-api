using CreditFlow.DataAccess.Repositories.Abstract;
using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using CreditFlow.Common.Enums;
using CreditFlow.Common.Models;

namespace CreditFlow.DataAccess.Repositories.Concrete
{
    public class LoanRepository : BaseRepository<Loan>, ILoanRepository
    {
        public LoanRepository(CreditFlowDbContext context) : base(context) { }

        public Task<Loan?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
        {
            return Set
                .Include(x => x.Client)
                .Include(x => x.LoanProduct)
                .Include(x => x.Installments.OrderBy(i => i.InstallmentNumber))
                .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        }

        public async Task<(IReadOnlyList<Loan> Items, int TotalCount)> GetPagedAsync(PagedRequestDto request, LoanStatus? status = null, int? clientId = null, CancellationToken cancellationToken = default)
        {
            request.Normalize();
            var query = Set.AsNoTracking().Where(x => !x.IsDeleted);
            if (status.HasValue) query = query.Where(x => x.Status == status.Value);
            if (clientId.HasValue) query = query.Where(x => x.ClientId == clientId.Value);
            if (!string.IsNullOrWhiteSpace(request.Search)) query = query.Where(x => x.LoanNumber.Contains(request.Search));
            var total = await query.CountAsync(cancellationToken);
            query = request.SortDescending ? query.OrderByDescending(x => x.DisbursementDate) : query.OrderBy(x => x.DisbursementDate);
            var items = await query.Skip((request.PageNumber - 1) * request.PageSize).Take(request.PageSize).ToListAsync(cancellationToken);
            return (items, total);
        }

        public async Task<IReadOnlyList<Loan>> GetByClientIdAsync(int clientId, CancellationToken cancellationToken = default)
        {
            return await Set
                .AsNoTracking()
                .Include(x => x.LoanProduct)
                .Include(x => x.Installments.OrderBy(i => i.InstallmentNumber))
                .Where(x => !x.IsDeleted && x.ClientId == clientId)
                .OrderByDescending(x => x.DisbursementDate)
                .ToListAsync(cancellationToken);
        }

        public async Task<int> GetNextSequenceNumberAsync(CancellationToken cancellationToken = default)
        {
            var lastNumber = await Set
                .Where(x => !x.IsDeleted && x.LoanNumber.StartsWith("PREST-"))
                .Select(x => x.LoanNumber.Substring(6))
                .OrderByDescending(x => x)
                .FirstOrDefaultAsync(cancellationToken);

            return int.TryParse(lastNumber, out var sequence) ? sequence + 1 : 1;
        }
    }
}

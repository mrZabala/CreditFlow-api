using CreditFlow.DataAccess.Repositories.Abstract;
using CreditFlow.Domain.Entities;
using CreditFlow.Common.Enums;
using Microsoft.EntityFrameworkCore;

namespace CreditFlow.DataAccess.Repositories.Concrete
{
    public class InstallmentRepository : BaseRepository<Installment>, IInstallmentRepository
    {
        public InstallmentRepository(CreditFlowDbContext context) : base(context) { }

        public async Task<IReadOnlyList<Installment>> GetPendingByLoanIdAsync(int loanId, CancellationToken cancellationToken = default)
        {
            return await Set
                .Where(x => !x.IsDeleted && x.LoanId == loanId && x.Status != InstallmentStatus.Paid)
                .OrderBy(x => x.InstallmentNumber)
                .ThenBy(x => x.DueDate)
                .ToListAsync(cancellationToken);
        }
    }
}

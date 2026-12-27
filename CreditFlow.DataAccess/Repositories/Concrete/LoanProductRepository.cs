using CreditFlow.DataAccess.Repositories.Abstract;
using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CreditFlow.DataAccess.Repositories.Concrete
{
    public class LoanProductRepository : BaseRepository<LoanProduct>, ILoanProductRepository
    {
        public LoanProductRepository(CreditFlowDbContext context) : base(context)
        {
        }

        public async Task<bool> ExistsByNameAsync(
            string normalizedName,
            int? excludeId = null,
            CancellationToken cancellationToken = default)
        {
            var query = Context.LoanProducts
                .AsNoTracking()
                .Where(p => !p.IsDeleted && p.Name.ToUpper() == normalizedName.ToUpper());

            if (excludeId.HasValue)
            {
                query = query.Where(p => p.Id != excludeId.Value);
            }

            return await query.AnyAsync(cancellationToken);
        }
    }
}

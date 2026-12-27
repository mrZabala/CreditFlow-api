using CreditFlow.Domain.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace CreditFlow.DataAccess.Repositories.Abstract
{
    public interface ILoanProductRepository : IBaseRepository<LoanProduct>
    {
        Task<bool> ExistsByNameAsync(string normalizedName, int? excludeId = null, CancellationToken cancellationToken = default);
    }
}

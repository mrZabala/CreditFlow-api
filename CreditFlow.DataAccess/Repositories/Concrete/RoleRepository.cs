using System.Threading;
using System.Threading.Tasks;
using CreditFlow.DataAccess.Repositories.Abstract;
using CreditFlow.Domain.Entities.Auth;
using Microsoft.EntityFrameworkCore;

namespace CreditFlow.DataAccess.Repositories.Concrete
{
    public class RoleRepository : BaseRepository<Role>, IRoleRepository
    {
        public RoleRepository(CreditFlowDbContext context) : base(context) { }
        public Task<Role> GetByNameAsync(string name, CancellationToken cancellationToken = default)
            => Set.FirstOrDefaultAsync(x => !x.IsDeleted && x.Name == name, cancellationToken);
    }
}

using CreditFlow.DataAccess.Repositories.Abstract;
using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CreditFlow.DataAccess.Repositories.Concrete
{
    public class BaseRepository<TEntity> : IBaseRepository<TEntity> where TEntity : BaseEntity
    {
        protected readonly CreditFlowDbContext Context;
        protected readonly DbSet<TEntity> Set;

        public BaseRepository(CreditFlowDbContext context)
        {
            Context = context;
            Set = context.Set<TEntity>();
        }

        public virtual Task<TEntity> GetByIdAsync(int id, CancellationToken cancellationToken = default) 
            => Set.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        public async Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default) 
            => await Set.AsNoTracking().Where(x => !x.IsDeleted).ToListAsync(cancellationToken);
        public Task AddAsync(TEntity entity, CancellationToken cancellationToken = default) 
            => Set.AddAsync(entity, cancellationToken).AsTask();
        public void Update(TEntity entity) 
            => Set.Update(entity);
        public void Delete(TEntity entity) 
        { entity.IsDeleted = true; Set.Update(entity); }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) 
            => Context.SaveChangesAsync(cancellationToken);
    }
}

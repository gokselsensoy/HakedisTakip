using BuildingBlocks.Domain.SeedWork;
using Modules.ProgressPayment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Modules.ProgressPayment.Infrastructure.Persistence.Repositories
{
    public class BaseRepository<T> : IRepository<T> where T : class, IAggregateRoot
    {
        protected readonly ProgressPaymentDbContext _context;
        private readonly DbSet<T> _dbSet;

        public BaseRepository(ProgressPaymentDbContext context)
        {
            _context = context;
            _dbSet = _context.Set<T>();
        }

        public void Add(T entity)
        {
            _dbSet.Add(entity);
        }

        public void Update(T entity)
        {
            _dbSet.Update(entity);
        }

        public void Delete(T entity)
        {
            _dbSet.Remove(entity);
        }

        public async Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _dbSet.FindAsync(new object[] { id }, cancellationToken);
        }

        public async Task<List<T>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _dbSet.ToListAsync(cancellationToken);
        }
    }
}

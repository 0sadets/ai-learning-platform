using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Linq.Expressions;

namespace AiLearningPlatform.Infrastructure.Repositories.Interfaces
{
    public interface IRepository<TEntity> where TEntity : class
    {
        IEnumerable<TEntity> Get(
           Expression<Func<TEntity, bool>> filter = null,
           Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy = null,
           params string[] includeProperties);

        TEntity GetById(object id);
        void Create(TEntity entity);
        void Update(TEntity entityToUpdate);
        void Delete(object id);
        void Delete(TEntity entityToDelete);
        void Save();
        Task AddAsync(TEntity entity);
        Task<List<TEntity>> GetAllAsync();
        Task SaveAsync();
        Task<TEntity?> GetByIdAsync(object id);
        Task<List<TEntity>> GetAsync(
            Expression<Func<TEntity, bool>>? filter = null,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
            string? includeProperties = null
        );
        Task<List<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate);
        Task<TEntity?> SingleOrDefaultAsync(
            Expression<Func<TEntity, bool>>? filter = null,
            string? includeProperties = null);
        Task<TEntity?> FirstOrDefaultAsync(
            Expression<Func<TEntity, bool>>? filter = null,
            string? includeProperties = null);


        Task<int> CountAsync(Expression<Func<TEntity, bool>>? predicate = null);
        Task<bool> ExistsAsync(Expression<Func<TEntity, bool>> predicate);
        EntityEntry<TEntity> Entry(TEntity entity);
        IQueryable<TEntity> Query();
        Task UpdateAsync(TEntity entityToUpdate);
        Task SaveAsync(
            CancellationToken cancellationToken = default);
        IQueryable<TEntity> Query(bool ignoreQueryFilters = false);
    }
}

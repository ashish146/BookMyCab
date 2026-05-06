using System.Linq.Expressions;
using BookMyCab.Application.Interfaces;
using BookMyCab.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Infrastructure.Repositories;

public class Repository<T>(BookMyCabDbContext context) : IRepository<T> where T : class
{
    private readonly DbSet<T> _set = context.Set<T>();

    public IQueryable<T> Query() => _set.AsQueryable();

    public async Task<T?> GetByIdAsync(int id) => await _set.FindAsync(id);

    public async Task<IEnumerable<T>> GetAllAsync() =>
        await _set.AsNoTracking().ToListAsync();

    public async Task<T?> FindAsync(Expression<Func<T, bool>> predicate) =>
        await _set.AsNoTracking().FirstOrDefaultAsync(predicate);

    public async Task<IEnumerable<T>> FindAllAsync(Expression<Func<T, bool>> predicate) =>
        await _set.AsNoTracking().Where(predicate).ToListAsync();

    public async Task AddAsync(T entity) => await _set.AddAsync(entity);

    public void Update(T entity) => _set.Update(entity);

    public void Remove(T entity) => _set.Remove(entity);
}

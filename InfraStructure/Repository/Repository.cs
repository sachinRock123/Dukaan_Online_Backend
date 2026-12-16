using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Application.Interfaces.IRepository;
using InfraStructure.Context;

namespace InfraStructure.Repository
{
    public class Repository<T> : IRepository<T> where T : class
    {
        protected readonly ApplicationDbContext _context;
        protected readonly DbSet<T> _table;

        public Repository(ApplicationDbContext context)
        {
            _context = context;
            _table = _context.Set<T>();
        }

        public async Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await _table.ToListAsync(cancellationToken);
        }

        public async Task<T> GetByIdAsync(object id, CancellationToken cancellationToken)
        {
            // Enforce EF Core global query filters by using IQueryable FirstOrDefaultAsync
            var keyProperty = _context.Model.FindEntityType(typeof(T))?.FindPrimaryKey()?.Properties.FirstOrDefault();
            if (keyProperty != null && keyProperty.PropertyInfo != null)
            {
                var parameter = Expression.Parameter(typeof(T), "e");
                var propertyAccess = Expression.Property(parameter, keyProperty.PropertyInfo);
                var convertedId = Convert.ChangeType(id, keyProperty.ClrType);
                var constant = Expression.Constant(convertedId, keyProperty.ClrType);
                var equals = Expression.Equal(propertyAccess, constant);
                var lambda = Expression.Lambda<Func<T, bool>>(equals, parameter);

                var result = await _table.FirstOrDefaultAsync(lambda, cancellationToken);
                return result!;
            }

            return (await _table.FindAsync(new object[] { id }, cancellationToken))!;
        }

        public async Task InsertAsync(T obj)
        {
            await _table.AddAsync(obj);
        }

        public async Task UpdateAsync(T obj)
        {
            _table.Attach(obj);
            _context.Entry(obj).State = EntityState.Modified;
        }

        public async Task DeleteAsync(object id, CancellationToken cancellationToken)
        {
            var existing = await GetByIdAsync(id, cancellationToken);
            if (existing != null)
            {
                _table.Remove(existing);
            }
        }

        public async Task SaveAsync(CancellationToken cancellationToken)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}

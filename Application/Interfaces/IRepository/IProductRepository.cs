using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces.IRepository
{
    public interface IProductRepository : IRepository<Product>
    {
        public Task<IEnumerable<Product>> GetAllWithVariantsAndSizesAsync(CancellationToken cancellationToken);
        public Task<IEnumerable<Product>> SearchWithVariantsAndSizesAsync(string searchTerm, CancellationToken cancellationToken);
        public Task<(IEnumerable<Product> Items, int TotalCount)> GetPagedWithVariantsAndSizesAsync(string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken);
    }
}

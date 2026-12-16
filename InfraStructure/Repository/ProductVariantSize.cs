using Application.Interfaces.IRepository;
using Microsoft.EntityFrameworkCore;
using InfraStructure.Context;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace InfraStructure.Repository
{
    internal class ProductVariantSize(ApplicationDbContext dbContext) : IProductVariantSize
    {
        private readonly ApplicationDbContext _dbContext = dbContext;

        public async Task<ICollection<Domain.Entities.ProductVariantSize>> GetByProductVariantSizeIdAsync(int productVariantId, CancellationToken cancellationToken)
        {
            var data = await _dbContext.ProductVariantSizes
                .Where(variant => variant.ProductVariantId == productVariantId)
                .ToListAsync(cancellationToken);

            return data ?? new List<Domain.Entities.ProductVariantSize>();
        }

        public async Task<bool> UpdateProductVariantSizeAsync(IEnumerable<Domain.Entities.ProductVariantSize> productVariantsizes, CancellationToken cancellationToken)
        {
            var list = productVariantsizes.ToList();
            var variantIds = list.Select(x => x.ProductVariantId).Where(id => id > 0).Distinct().ToList();

            if (variantIds.Count > 0)
            {
                var existing = await _dbContext.ProductVariantSizes
                    .Where(x => variantIds.Contains(x.ProductVariantId))
                    .ToListAsync(cancellationToken);

                if (existing.Count > 0)
                {
                    _dbContext.ProductVariantSizes.RemoveRange(existing);
                    await _dbContext.SaveChangesAsync(cancellationToken);
                }
            }

            var toAdd = list.Select(x => new Domain.Entities.ProductVariantSize
            {
                ProductVariantId = x.ProductVariantId,
                SizeId = x.SizeId
            }).ToList();

            if (toAdd.Count > 0)
            {
                await _dbContext.ProductVariantSizes.AddRangeAsync(toAdd, cancellationToken);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            return true;
        }
    }
}

using Application.Features.WishlistFeature.DTOs;
using Domain.Entities;
using System.Linq;

namespace Application.Features.WishlistFeature.Mappers
{
    public static class WishlistMappingExtensions
    {
        public static WishlistItemResponse ToWishlistItemDto(this Wishlist item)
        {
            var product = item.Product;
            var variants = product?.ProductVariants ?? [];
            var primaryVariant = variants.FirstOrDefault();

            var price = variants.Select(v => v.Price).Where(p => p > 0).DefaultIfEmpty(0).Min();
            var salePrice = variants.Select(v => v.SalePrice).Where(p => p > 0).DefaultIfEmpty(0).Min();
            var totalInventory = variants.Sum(v => v.Inventory);

            return new WishlistItemResponse
            {
                WishlistId = item.WishlistId,
                ProductId = item.ProductId,
                ProductName = product?.Name ?? string.Empty,
                ProductDescription = product?.Description,
                BrandName = product?.Brand?.Name,
                CategoryName = product?.Category?.Name,
                Price = price,
                SalePrice = salePrice > 0 && salePrice < price ? salePrice : null,
                ImageUrl = primaryVariant?.Image?.FirstOrDefault(),
                Inventory = totalInventory,
                InStock = totalInventory > 0
            };
        }
    }
}

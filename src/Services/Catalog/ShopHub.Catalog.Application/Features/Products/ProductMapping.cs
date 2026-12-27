using System.Linq.Expressions;
using ShopHub.Catalog.Domain.Entities;

namespace ShopHub.Catalog.Application.Features.Products;

public static class ProductMapping
{
    public static readonly Expression<
        Func<Product, ProductResponse>> Projection =
        product => new ProductResponse(
            product.Id,
            product.CategoryId,
            product.Category.Name,
            product.Name,
            product.Description,
            product.Sku,
            product.Price,
            product.ImageUrl,
            product.IsActive,
            product.CreatedAt,
            product.UpdatedAt,
            Convert.ToHexString(product.RowVersion));

    public static ProductResponse ToResponse(
        this Product product)
    {
        return new ProductResponse(
            product.Id,
            product.CategoryId,
            product.Category.Name,
            product.Name,
            product.Description,
            product.Sku,
            product.Price,
            product.ImageUrl,
            product.IsActive,
            product.CreatedAt,
            product.UpdatedAt,
            Convert.ToHexString(product.RowVersion));
    }
}

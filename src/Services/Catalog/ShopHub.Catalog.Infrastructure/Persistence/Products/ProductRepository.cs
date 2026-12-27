using ShopHub.Catalog.Application.Features.Products;
using ShopHub.Catalog.Application.Contracts;
using Microsoft.EntityFrameworkCore;
using ShopHub.Catalog.Domain.Entities;

namespace ShopHub.Catalog.Infrastructure.Persistence.Products;

internal sealed class ProductRepository(CatalogDbContext dbContext) : IProductRepository
{
    public Task<PagedResponse<ProductResponse>> SearchAsync(
        ProductQuery query, bool? isActive, CancellationToken cancellationToken) =>
        ProductQueryService.ExecuteAsync(query, isActive, dbContext, cancellationToken);

    public Task<ProductResponse?> GetAsync(Guid id, bool includeInactive, CancellationToken cancellationToken) =>
        dbContext.Products.AsNoTracking()
            .Where(product => product.Id == id && (includeInactive || product.IsActive))
            .Select(ProductMapping.Projection)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<ProductResponse[]> GetActiveBatchAsync(Guid[] ids, CancellationToken cancellationToken) =>
        dbContext.Products.AsNoTracking()
            .Where(product => product.IsActive && ids.Contains(product.Id))
            .Select(ProductMapping.Projection)
            .ToArrayAsync(cancellationToken);

    public Task<Product?> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Products.SingleOrDefaultAsync(product => product.Id == id, cancellationToken);

    public Task<bool> SkuExistsAsync(string sku, Guid? excludingId, CancellationToken cancellationToken) =>
        dbContext.Products.AnyAsync(product => product.Sku == sku &&
            (!excludingId.HasValue || product.Id != excludingId.Value), cancellationToken);

    public Task<bool> CategoryHasProductsAsync(Guid categoryId, CancellationToken cancellationToken) =>
        dbContext.Products.AnyAsync(product => product.CategoryId == categoryId, cancellationToken);

    public void Add(Product product) => dbContext.Products.Add(product);
}

using ShopHub.Catalog.Application.Contracts;
using ShopHub.Catalog.Domain.Entities;

namespace ShopHub.Catalog.Application.Features.Products;

public interface IProductRepository
{
    Task<PagedResponse<ProductResponse>> SearchAsync(ProductQuery query, bool? isActive, CancellationToken cancellationToken);
    Task<ProductResponse?> GetAsync(Guid id, bool includeInactive, CancellationToken cancellationToken);
    Task<ProductResponse[]> GetActiveBatchAsync(Guid[] ids, CancellationToken cancellationToken);
    Task<Product?> LoadAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> SkuExistsAsync(string sku, Guid? excludingId, CancellationToken cancellationToken);
    Task<bool> CategoryHasProductsAsync(Guid categoryId, CancellationToken cancellationToken);
    void Add(Product product);
}

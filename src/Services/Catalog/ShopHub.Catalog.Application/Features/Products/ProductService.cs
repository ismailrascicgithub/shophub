using ShopHub.Catalog.Contracts;
using ShopHub.Catalog.Domain.Entities;
using ShopHub.Catalog.Features.Categories;
using ShopHub.Catalog.Validation;

namespace ShopHub.Catalog.Features.Products;

public sealed class ProductService(
    IProductRepository products,
    ICategoryRepository categories,
    ICatalogUnitOfWork unitOfWork)
{
    public Task<PagedResponse<ProductResponse>> SearchAsync(
        ProductQuery query, bool? isActive, CancellationToken cancellationToken)
    {
        CatalogValidationException.ThrowIfInvalid(ProductQueryValidator.Validate(query));
        return products.SearchAsync(query, isActive, cancellationToken);
    }

    public async Task<ProductResponse> GetAsync(Guid id, bool includeInactive, CancellationToken cancellationToken)
    {
        return await products.GetAsync(id, includeInactive, cancellationToken)
            ?? throw new CatalogNotFoundException("Product not found");
    }

    public Task<ProductResponse[]> GetBatchAsync(Guid[] ids, CancellationToken cancellationToken)
    {
        if (ids.Length is < 1 or > 100 || ids.Contains(Guid.Empty))
        {
            throw new CatalogValidationException(new()
            {
                ["ids"] = ["Supply between 1 and 100 valid product IDs."]
            });
        }

        return products.GetActiveBatchAsync(ids, cancellationToken);
    }

    public async Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken)
    {
        CatalogValidationException.ThrowIfInvalid(ProductValidator.Validate(
            request.CategoryId, request.Name, request.Description, request.Sku, request.Price, request.ImageUrl));
        var category = await GetCategoryForWriteAsync(request.CategoryId, cancellationToken);
        await CheckSkuAsync(request.Sku, null, cancellationToken);

        var product = new Product();
        product.UpdateDetails(category, request.Name, request.Description, request.Sku,
            request.Price, request.ImageUrl, request.IsActive);
        product.CreatedAt = product.UpdatedAt;
        products.Add(product);
        await SaveProductAsync(cancellationToken);
        return product.ToResponse();
    }

    public async Task<ProductResponse> UpdateAsync(
        Guid id, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        CatalogValidationException.ThrowIfInvalid(ProductValidator.Validate(
            request.CategoryId, request.Name, request.Description, request.Sku, request.Price, request.ImageUrl));
        var product = await LoadProductAsync(id, cancellationToken);
        EnsureVersion(product, request.RowVersion);
        var category = await GetCategoryForWriteAsync(request.CategoryId, cancellationToken);
        await CheckSkuAsync(request.Sku, id, cancellationToken);

        product.UpdateDetails(category, request.Name, request.Description, request.Sku,
            request.Price, request.ImageUrl, request.IsActive);
        await SaveProductAsync(cancellationToken);
        return product.ToResponse();
    }

    public async Task DeactivateAsync(Guid id, string rowVersion, CancellationToken cancellationToken)
    {
        var product = await LoadProductAsync(id, cancellationToken);
        EnsureVersion(product, rowVersion);
        if (product.Deactivate())
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    private static void EnsureVersion(Product product, string version)
    {
        if (!string.Equals(Convert.ToHexString(product.RowVersion), version, StringComparison.OrdinalIgnoreCase))
            throw new CatalogConflictException("Product changed", "Reload the product before editing it again.");
    }

    private async Task<Product> LoadProductAsync(Guid id, CancellationToken cancellationToken)
    {
        return await products.LoadAsync(id, cancellationToken)
            ?? throw new CatalogNotFoundException("Product not found");
    }

    private async Task<Category> GetCategoryForWriteAsync(Guid id, CancellationToken cancellationToken)
    {
        return await categories.LoadAsync(id, cancellationToken)
            ?? throw new CatalogValidationException(new()
            {
                ["categoryId"] = ["The selected category does not exist."]
            });
    }

    private async Task CheckSkuAsync(string sku, Guid? excludingId, CancellationToken cancellationToken)
    {
        if (await products.SkuExistsAsync(Product.NormalizeSku(sku), excludingId, cancellationToken))
        {
            throw SkuConflict();
        }
    }

    private async Task SaveProductAsync(CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (CatalogPersistenceConflictException exception)
        {
            throw exception.IsUniqueViolation ? SkuConflict() : new CatalogConflictException("Product persistence conflict");
        }
    }

    private static CatalogConflictException SkuConflict() =>
        new("SKU already exists", "A product with this SKU already exists.");
}

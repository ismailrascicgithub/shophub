using ShopHub.Catalog.Application.Features.Products;
using ShopHub.Catalog.Application.Validation;
using ShopHub.Catalog.Application.Contracts;
using ShopHub.Catalog.Domain.Entities;

namespace ShopHub.Catalog.Application.Features.Categories;

public sealed class CategoryService(
    ICategoryRepository categories,
    IProductRepository products,
    ICatalogUnitOfWork unitOfWork)
{
    public Task<List<CategoryResponse>> ListAsync(CancellationToken cancellationToken) =>
        categories.ListAsync(cancellationToken);

    public async Task<CategoryResponse> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        return await categories.GetAsync(id, cancellationToken)
            ?? throw new CatalogNotFoundException("Category not found");
    }

    public async Task<CategoryResponse> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        CatalogValidationException.ThrowIfInvalid(CategoryValidator.Validate(request.Name, request.Description));
        await CheckNameAsync(request.Name, null, cancellationToken);

        var category = new Category();
        category.UpdateDetails(request.Name, request.Description);
        categories.Add(category);
        await SaveCategoryAsync(cancellationToken);
        return category.ToResponse();
    }

    public async Task<CategoryResponse> UpdateAsync(
        Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken)
    {
        CatalogValidationException.ThrowIfInvalid(CategoryValidator.Validate(request.Name, request.Description));
        var category = await LoadCategoryAsync(id, cancellationToken);
        await CheckNameAsync(request.Name, id, cancellationToken);

        category.UpdateDetails(request.Name, request.Description);
        await SaveCategoryAsync(cancellationToken);
        return category.ToResponse();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var category = await LoadCategoryAsync(id, cancellationToken);
        if (await products.CategoryHasProductsAsync(id, cancellationToken))
        {
            throw CategoryHasProducts();
        }

        categories.Remove(category);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (CatalogPersistenceConflictException exception) when (!exception.IsUniqueViolation)
        {
            throw CategoryHasProducts();
        }
    }

    private async Task<Category> LoadCategoryAsync(Guid id, CancellationToken cancellationToken)
    {
        return await categories.LoadAsync(id, cancellationToken)
            ?? throw new CatalogNotFoundException("Category not found");
    }

    private async Task CheckNameAsync(string name, Guid? excludingId, CancellationToken cancellationToken)
    {
        if (await categories.NameExistsAsync(name.Trim(), excludingId, cancellationToken))
        {
            throw CategoryConflict();
        }
    }

    private async Task SaveCategoryAsync(CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (CatalogPersistenceConflictException exception) when (exception.IsUniqueViolation)
        {
            throw CategoryConflict();
        }
    }

    private static CatalogConflictException CategoryConflict() =>
        new("Category already exists", "A category with this name already exists.");

    private static CatalogConflictException CategoryHasProducts() =>
        new("Category cannot be deleted", "The category contains existing products.");
}

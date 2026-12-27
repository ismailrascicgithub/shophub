using ShopHub.Catalog.Application.Features.Categories;
using Microsoft.EntityFrameworkCore;
using ShopHub.Catalog.Domain.Entities;

namespace ShopHub.Catalog.Infrastructure.Persistence.Categories;

internal sealed class CategoryRepository(CatalogDbContext dbContext) : ICategoryRepository
{
    public Task<List<CategoryResponse>> ListAsync(CancellationToken cancellationToken) =>
        dbContext.Categories.AsNoTracking()
            .OrderBy(category => category.Name)
            .Select(CategoryMapping.Projection)
            .ToListAsync(cancellationToken);

    public Task<CategoryResponse?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Categories.AsNoTracking()
            .Where(category => category.Id == id)
            .Select(CategoryMapping.Projection)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<Category?> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Categories.SingleOrDefaultAsync(category => category.Id == id, cancellationToken);

    public Task<bool> NameExistsAsync(string name, Guid? excludingId, CancellationToken cancellationToken) =>
        dbContext.Categories.AnyAsync(category => category.Name == name &&
            (!excludingId.HasValue || category.Id != excludingId.Value), cancellationToken);

    public void Add(Category category) => dbContext.Categories.Add(category);
    public void Remove(Category category) => dbContext.Categories.Remove(category);
}

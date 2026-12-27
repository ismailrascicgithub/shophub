using ShopHub.Catalog.Domain.Entities;

namespace ShopHub.Catalog.Application.Features.Categories;

public interface ICategoryRepository
{
    Task<List<CategoryResponse>> ListAsync(CancellationToken cancellationToken);
    Task<CategoryResponse?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<Category?> LoadAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> NameExistsAsync(string name, Guid? excludingId, CancellationToken cancellationToken);
    void Add(Category category);
    void Remove(Category category);
}

using System.Linq.Expressions;
using ShopHub.Catalog.Domain.Entities;

namespace ShopHub.Catalog.Application.Features.Categories;

public static class CategoryMapping
{
    public static readonly Expression<
        Func<Category, CategoryResponse>> Projection =
        category => new CategoryResponse(
            category.Id,
            category.Name,
            category.Description,
            category.CreatedAt);

    public static CategoryResponse ToResponse(
        this Category category)
    {
        return new CategoryResponse(
            category.Id,
            category.Name,
            category.Description,
            category.CreatedAt);
    }
}

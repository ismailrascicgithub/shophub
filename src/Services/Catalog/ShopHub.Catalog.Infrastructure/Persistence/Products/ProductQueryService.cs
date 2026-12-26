using ShopHub.Catalog.Application.Features.Products;
using ShopHub.Catalog.Application.Contracts;
using Microsoft.EntityFrameworkCore;
using ShopHub.Catalog.Domain.Entities;
using ShopHub.Catalog.Infrastructure.Persistence;

namespace ShopHub.Catalog.Infrastructure.Persistence.Products;

internal static class ProductQueryService
{
    public static async Task<PagedResponse<ProductResponse>>
        ExecuteAsync(
            ProductQuery request,
            bool? isActive,
            CatalogDbContext dbContext,
            CancellationToken cancellationToken)
    {
        IQueryable<Product> query = dbContext.Products
            .AsNoTracking();

        if (isActive.HasValue)
        {
            query = query.Where(
                x => x.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();

            query = query.Where(x =>
                x.Name.Contains(search) ||
                x.Description.Contains(search) ||
                x.Sku.Contains(search));
        }

        if (request.CategoryId.HasValue)
        {
            query = query.Where(
                x => x.CategoryId ==
                     request.CategoryId.Value);
        }

        if (request.MinPrice.HasValue)
        {
            query = query.Where(
                x => x.Price >= request.MinPrice.Value);
        }

        if (request.MaxPrice.HasValue)
        {
            query = query.Where(
                x => x.Price <= request.MaxPrice.Value);
        }

        var totalCount = await query.CountAsync(
            cancellationToken);

        var orderedQuery = ApplySorting(
            query,
            request.SortBy,
            request.SortDirection);

        var items = await orderedQuery
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(ProductMapping.Projection)
            .ToListAsync(cancellationToken);

        return new PagedResponse<ProductResponse>(
            items,
            request.Page,
            request.PageSize,
            totalCount);
    }

    private static IOrderedQueryable<Product> ApplySorting(
        IQueryable<Product> query,
        string sortBy,
        string sortDirection)
    {
        var descending = sortDirection.Equals(
            "desc",
            StringComparison.OrdinalIgnoreCase);

        var orderedQuery = (
            sortBy.ToLowerInvariant(),
            descending) switch
        {
            ("price", true) =>
                query.OrderByDescending(x => x.Price),

            ("price", false) =>
                query.OrderBy(x => x.Price),

            ("createdat", true) =>
                query.OrderByDescending(x => x.CreatedAt),

            ("createdat", false) =>
                query.OrderBy(x => x.CreatedAt),

            (_, true) =>
                query.OrderByDescending(x => x.Name),

            _ =>
                query.OrderBy(x => x.Name)
        };

        return orderedQuery.ThenBy(x => x.Id);
    }
}
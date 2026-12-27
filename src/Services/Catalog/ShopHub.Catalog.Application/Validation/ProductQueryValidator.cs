using ShopHub.Catalog.Application.Features.Products;

namespace ShopHub.Catalog.Application.Validation;

internal static class ProductQueryValidator
{
    public static Dictionary<string, string[]> Validate(
        ProductQuery query)
    {
        var errors = new Dictionary<string, string[]>();

        if (query.Page < 1 || query.Page > 1_000_000)
        {
            errors["page"] =
                ["Page must be between 1 and 1000000."];
        }

        if (query.PageSize < 1 || query.PageSize > 100)
        {
            errors["pageSize"] =
                ["Page size must be between 1 and 100."];
        }

        if (query.Search?.Trim().Length > 200)
        {
            errors["search"] =
                ["Search cannot exceed 200 characters."];
        }

        if (query.CategoryId == Guid.Empty)
        {
            errors["categoryId"] =
                ["Category ID cannot be empty."];
        }

        if (query.MinPrice is < 0)
        {
            errors["minPrice"] =
                ["Minimum price cannot be negative."];
        }

        if (query.MaxPrice is < 0)
        {
            errors["maxPrice"] =
                ["Maximum price cannot be negative."];
        }

        if (query.MinPrice.HasValue &&
            query.MaxPrice.HasValue &&
            query.MinPrice.Value > query.MaxPrice.Value)
        {
            errors["maxPrice"] =
                ["Maximum price must be greater than or equal to minimum price."];
        }

        if (query.SortBy.ToLowerInvariant()
            is not ("name" or "price" or "createdat"))
        {
            errors["sortBy"] =
                ["Supported sort fields are name, price and createdAt."];
        }

        if (query.SortDirection.ToLowerInvariant()
            is not ("asc" or "desc"))
        {
            errors["sortDirection"] =
                ["Sort direction must be asc or desc."];
        }

        return errors;
    }
}
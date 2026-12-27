using ShopHub.Catalog.Application.Features.Categories;
using ShopHub.Catalog.Endpoints;
using ShopHub.Common.Authentication;

namespace ShopHub.Catalog.Features.Categories;

public static class CategoryEndpoints
{
    public static IEndpointRouteBuilder MapCategoryEndpoints(
    this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/categories")
            .WithTags("Categories")
            .AddEndpointFilter<CatalogErrorFilter>();

        group.MapGet("/", GetCategories)
            .WithName("GetCategories")
            .WithSummary("Get all product categories")
            .Produces<List<CategoryResponse>>(
                StatusCodes.Status200OK)
            .AllowAnonymous();

        group.MapGet("/{id:guid}", GetCategory)
            .WithName("GetCategory")
            .WithSummary("Get a category by ID")
            .Produces<CategoryResponse>(
                StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .AllowAnonymous();

        group.MapPost("/", CreateCategory)
            .WithName("CreateCategory")
            .WithSummary("Create a product category")
            .Produces<CategoryResponse>(
                StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .RequireAuthorization(ShopHubPolicies.Admin);

        group.MapPut("/{id:guid}", UpdateCategory)
            .WithName("UpdateCategory")
            .WithSummary("Update a product category")
            .Produces<CategoryResponse>(
                StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .RequireAuthorization(ShopHubPolicies.Admin);

        group.MapDelete("/{id:guid}", DeleteCategory)
            .WithName("DeleteCategory")
            .WithSummary("Delete an empty category")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .RequireAuthorization(ShopHubPolicies.Admin);

        return app;
    }

    private static async Task<IResult> GetCategories(
        CategoryService categories, CancellationToken cancellationToken) =>
        Results.Ok(await categories.ListAsync(cancellationToken));

    private static async Task<IResult> GetCategory(
        Guid id, CategoryService categories, CancellationToken cancellationToken) =>
        Results.Ok(await categories.GetAsync(id, cancellationToken));

    private static async Task<IResult> CreateCategory(
        CreateCategoryRequest request, CategoryService categories, CancellationToken cancellationToken)
    {
        var category = await categories.CreateAsync(request, cancellationToken);
        return Results.Created($"/api/categories/{category.Id}", category);
    }

    private static async Task<IResult> UpdateCategory(
        Guid id, UpdateCategoryRequest request, CategoryService categories, CancellationToken cancellationToken) =>
        Results.Ok(await categories.UpdateAsync(id, request, cancellationToken));

    private static async Task<IResult> DeleteCategory(
        Guid id, CategoryService categories, CancellationToken cancellationToken)
    {
        await categories.DeleteAsync(id, cancellationToken);
        return Results.NoContent();
    }
}

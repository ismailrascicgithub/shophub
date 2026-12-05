using Microsoft.EntityFrameworkCore;
using ShopHub.Catalog.Domain.Entities;
using ShopHub.Catalog.Infrastructure.Persistence;
using ShopHub.Catalog.Validation;
using ShopHub.Common.Authentication;

namespace ShopHub.Catalog.Features.Categories;

public static class CategoryEndpoints
{
    public static IEndpointRouteBuilder MapCategoryEndpoints(
    this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/categories")
            .WithTags("Categories");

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
        CatalogDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var categories = await dbContext.Categories
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(CategoryMapping.Projection)
            .ToListAsync(cancellationToken);

        return Results.Ok(categories);
    }

    private static async Task<IResult> GetCategory(
        Guid id,
        CatalogDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var category = await dbContext.Categories
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(CategoryMapping.Projection)
            .SingleOrDefaultAsync(cancellationToken);

        return category is null
            ? Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Category not found")
            : Results.Ok(category);
    }

    private static async Task<IResult> CreateCategory(
        CreateCategoryRequest request,
        CatalogDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var errors = CategoryValidator.Validate(
            request.Name,
            request.Description);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var name = request.Name.Trim();

        var exists = await dbContext.Categories
            .AnyAsync(
                x => x.Name == name,
                cancellationToken);

        if (exists)
        {
            return CategoryConflict();
        }

        var category = new Category
        {
            Name = name,
            Description =
                request.Description?.Trim() ?? string.Empty
        };

        dbContext.Categories.Add(category);

        try
        {
            await dbContext.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateException exception)
            when (DatabaseErrors
                .IsUniqueConstraintViolation(exception))
        {
            return CategoryConflict();
        }

        return Results.Created(
            $"/api/categories/{category.Id}",
            category.ToResponse());
    }

    private static async Task<IResult> UpdateCategory(
        Guid id,
        UpdateCategoryRequest request,
        CatalogDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var errors = CategoryValidator.Validate(
            request.Name,
            request.Description);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var category = await dbContext.Categories
            .SingleOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);

        if (category is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Category not found");
        }

        var name = request.Name.Trim();

        var exists = await dbContext.Categories
            .AnyAsync(
                x => x.Name == name && x.Id != id,
                cancellationToken);

        if (exists)
        {
            return CategoryConflict();
        }

        category.Name = name;
        category.Description =
            request.Description?.Trim() ?? string.Empty;

        try
        {
            await dbContext.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateException exception)
            when (DatabaseErrors
                .IsUniqueConstraintViolation(exception))
        {
            return CategoryConflict();
        }

        return Results.Ok(category.ToResponse());
    }

    private static async Task<IResult> DeleteCategory(
        Guid id,
        CatalogDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var category = await dbContext.Categories
            .SingleOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);

        if (category is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Category not found");
        }

        var hasProducts = await dbContext.Products
            .AnyAsync(
                x => x.CategoryId == id,
                cancellationToken);

        if (hasProducts)
        {
            return CategoryHasProducts();
        }

        dbContext.Categories.Remove(category);

        try
        {
            await dbContext.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateException exception)
            when (DatabaseErrors
                .IsConstraintViolation(exception))
        {
            return CategoryHasProducts();
        }

        return Results.NoContent();
    }

    private static IResult CategoryConflict()
    {
        return Results.Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Category already exists",
            detail: "A category with this name already exists.");
    }

    private static IResult CategoryHasProducts()
    {
        return Results.Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Category cannot be deleted",
            detail: "The category contains existing products.");
    }
}
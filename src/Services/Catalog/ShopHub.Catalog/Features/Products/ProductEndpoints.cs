using Microsoft.EntityFrameworkCore;
using ShopHub.Catalog.Domain.Entities;
using ShopHub.Catalog.Infrastructure.Persistence;
using ShopHub.Catalog.Validation;
using ShopHub.Common.Authentication;

namespace ShopHub.Catalog.Features.Products;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/products")
            .WithTags("Products");

        group.MapGet("/", GetProducts)
            .WithName("GetProducts")
            .AllowAnonymous();

        group.MapGet("/{id:guid}", GetProduct)
            .WithName("GetProduct")
            .AllowAnonymous();

        group.MapPost("/", CreateProduct)
            .WithName("CreateProduct")
            .RequireAuthorization(ShopHubPolicies.Admin);

        group.MapPut("/{id:guid}", UpdateProduct)
            .WithName("UpdateProduct")
            .RequireAuthorization(ShopHubPolicies.Admin);

        group.MapDelete("/{id:guid}", DeleteProduct)
            .WithName("DeleteProduct")
            .RequireAuthorization(ShopHubPolicies.Admin);

        var adminGroup = app.MapGroup("/api/admin/products")
            .WithTags("Admin Products")
            .RequireAuthorization(ShopHubPolicies.Admin);

        adminGroup.MapGet("/", GetAdminProducts)
            .WithName("GetAdminProducts");

        adminGroup.MapGet("/{id:guid}", GetAdminProduct)
            .WithName("GetAdminProduct");

        return app;
    }

    private static async Task<IResult> GetProducts(
    [AsParameters] ProductQuery request,
    CatalogDbContext dbContext,
    CancellationToken cancellationToken)
    {
        var errors = ProductQueryValidator.Validate(request);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var response = await ProductQueryService.ExecuteAsync(
            request,
            true,
            dbContext,
            cancellationToken);

        return Results.Ok(response);
    }

    private static async Task<IResult> GetAdminProducts(
        [AsParameters] ProductQuery request,
        bool? isActive,
        CatalogDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var errors = ProductQueryValidator.Validate(request);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var response = await ProductQueryService.ExecuteAsync(
            request,
            isActive,
            dbContext,
            cancellationToken);

        return Results.Ok(response);
    }

    private static Task<IResult> GetProduct(
        Guid id,
        CatalogDbContext dbContext,
        CancellationToken cancellationToken)
    {
        return GetProductById(
            id,
            false,
            dbContext,
            cancellationToken);
    }

    private static Task<IResult> GetAdminProduct(
        Guid id,
        CatalogDbContext dbContext,
        CancellationToken cancellationToken)
    {
        return GetProductById(
            id,
            true,
            dbContext,
            cancellationToken);
    }

    private static async Task<IResult> GetProductById(
        Guid id,
        bool includeInactive,
        CatalogDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var product = await dbContext.Products
            .AsNoTracking()
            .Where(x =>
                x.Id == id &&
                (includeInactive || x.IsActive))
            .Select(ProductMapping.Projection)
            .SingleOrDefaultAsync(cancellationToken);

        return product is null
            ? ProductNotFound()
            : Results.Ok(product);
    }

    private static async Task<IResult> CreateProduct(
        CreateProductRequest request,
        CatalogDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var errors = ProductValidator.Validate(
            request.CategoryId,
            request.Name,
            request.Description,
            request.Sku,
            request.Price,
            request.ImageUrl);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var category = await dbContext.Categories
            .SingleOrDefaultAsync(
                x => x.Id == request.CategoryId,
                cancellationToken);

        if (category is null)
        {
            return CategoryNotFound();
        }

        var sku = request.Sku.Trim().ToUpperInvariant();

        var skuExists = await dbContext.Products
            .AnyAsync(
                x => x.Sku == sku,
                cancellationToken);

        if (skuExists)
        {
            return SkuConflict();
        }

        var now = DateTimeOffset.UtcNow;

        var product = new Product
        {
            CategoryId = category.Id,
            Category = category,
            Name = request.Name.Trim(),
            Description =
                request.Description?.Trim() ?? string.Empty,
            Sku = sku,
            Price = request.Price,
            ImageUrl = NormalizeImageUrl(request.ImageUrl),
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Products.Add(product);

        try
        {
            await dbContext.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateException exception)
            when (DatabaseErrors
                .IsUniqueConstraintViolation(exception))
        {
            return SkuConflict();
        }
        catch (DbUpdateException exception)
            when (DatabaseErrors
                .IsConstraintViolation(exception))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Product persistence conflict");
        }

        var location = product.IsActive
            ? $"/api/products/{product.Id}"
            : $"/api/admin/products/{product.Id}";

        return Results.Created(
            location,
            product.ToResponse());
    }

    private static async Task<IResult> UpdateProduct(
        Guid id,
        UpdateProductRequest request,
        CatalogDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var errors = ProductValidator.Validate(
            request.CategoryId,
            request.Name,
            request.Description,
            request.Sku,
            request.Price,
            request.ImageUrl);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var product = await dbContext.Products
            .Include(x => x.Category)
            .SingleOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);

        if (product is null)
        {
            return ProductNotFound();
        }

        var category = await dbContext.Categories
            .SingleOrDefaultAsync(
                x => x.Id == request.CategoryId,
                cancellationToken);

        if (category is null)
        {
            return CategoryNotFound();
        }

        var sku = request.Sku.Trim().ToUpperInvariant();

        var skuExists = await dbContext.Products
            .AnyAsync(
                x => x.Sku == sku && x.Id != id,
                cancellationToken);

        if (skuExists)
        {
            return SkuConflict();
        }

        product.CategoryId = category.Id;
        product.Category = category;
        product.Name = request.Name.Trim();
        product.Description =
            request.Description?.Trim() ?? string.Empty;
        product.Sku = sku;
        product.Price = request.Price;
        product.ImageUrl =
            NormalizeImageUrl(request.ImageUrl);
        product.IsActive = request.IsActive;
        product.UpdatedAt = DateTimeOffset.UtcNow;

        try
        {
            await dbContext.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateException exception)
            when (DatabaseErrors
                .IsUniqueConstraintViolation(exception))
        {
            return SkuConflict();
        }
        catch (DbUpdateException exception)
            when (DatabaseErrors
                .IsConstraintViolation(exception))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Product persistence conflict");
        }

        return Results.Ok(product.ToResponse());
    }

    private static async Task<IResult> DeleteProduct(
        Guid id,
        CatalogDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var product = await dbContext.Products
            .SingleOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);

        if (product is null)
        {
            return ProductNotFound();
        }

        if (!product.IsActive)
        {
            return Results.NoContent();
        }

        product.IsActive = false;
        product.UpdatedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(
            cancellationToken);

        return Results.NoContent();
    }

    private static string? NormalizeImageUrl(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static IResult ProductNotFound()
    {
        return Results.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Product not found");
    }

    private static IResult CategoryNotFound()
    {
        return Results.ValidationProblem(
            new Dictionary<string, string[]>
            {
                ["categoryId"] =
                    ["The selected category does not exist."]
            });
    }

    private static IResult SkuConflict()
    {
        return Results.Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "SKU already exists",
            detail: "A product with this SKU already exists.");
    }
}
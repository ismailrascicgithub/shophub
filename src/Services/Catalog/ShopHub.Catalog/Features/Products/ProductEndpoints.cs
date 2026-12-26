using ShopHub.Catalog.Application.Features.Products;
using ShopHub.Catalog.Application.Contracts;
using ShopHub.Catalog.Endpoints;
using ShopHub.Common.Authentication;

namespace ShopHub.Catalog.Features.Products;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/products")
            .WithTags("Products")
            .AddEndpointFilter<CatalogErrorFilter>();

        group.MapGet("/", GetProducts)
            .WithName("GetProducts")
            .WithSummary("Search and browse active products")
            .Produces<PagedResponse<ProductResponse>>(
                StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .AllowAnonymous();

        group.MapGet("/{id:guid}", GetProduct)
            .WithName("GetProduct")
            .WithSummary("Get an active product by ID")
            .Produces<ProductResponse>(
                StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .AllowAnonymous();

        group.MapPost("/batch", GetProductBatch)
            .WithName("GetProductBatch")
            .WithSummary("Get up to 100 active products by their IDs")
            .Produces<ProductResponse[]>()
            .ProducesValidationProblem()
            .AllowAnonymous();

        group.MapPost("/", CreateProduct)
            .WithName("CreateProduct")
            .WithSummary("Create a product")
            .Produces<ProductResponse>(
                StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .RequireAuthorization(ShopHubPolicies.Admin);

        group.MapPut("/{id:guid}", UpdateProduct)
            .WithName("UpdateProduct")
            .WithSummary("Update a product")
            .Produces<ProductResponse>(
                StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .RequireAuthorization(ShopHubPolicies.Admin);

        group.MapDelete("/{id:guid}", DeleteProduct)
            .WithName("DeleteProduct")
            .WithSummary("Deactivate a product")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .RequireAuthorization(ShopHubPolicies.Admin);

        var adminGroup = app.MapGroup("/api/admin/products")
            .WithTags("Admin Products")
            .AddEndpointFilter<CatalogErrorFilter>()
            .RequireAuthorization(ShopHubPolicies.Admin);

        adminGroup.MapGet("/", GetAdminProducts)
            .WithName("GetAdminProducts")
            .WithSummary("Search active and inactive products")
            .Produces<PagedResponse<ProductResponse>>(
                StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        adminGroup.MapGet("/{id:guid}", GetAdminProduct)
            .WithName("GetAdminProduct")
            .WithSummary("Get any product by ID")
            .Produces<ProductResponse>(
                StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        return app;
    }
    private static async Task<IResult> GetProducts(
        [AsParameters] ProductQuery request,
        ProductService products,
        CancellationToken cancellationToken) =>
        Results.Ok(await products.SearchAsync(request, true, cancellationToken));

    private static async Task<IResult> GetProductBatch(
        Guid[] ids,
        ProductService products,
        CancellationToken cancellationToken) =>
        Results.Ok(await products.GetBatchAsync(ids, cancellationToken));

    private static async Task<IResult> GetAdminProducts(
        [AsParameters] ProductQuery request,
        bool? isActive,
        ProductService products,
        CancellationToken cancellationToken) =>
        Results.Ok(await products.SearchAsync(request, isActive, cancellationToken));

    private static async Task<IResult> GetProduct(
        Guid id, ProductService products, CancellationToken cancellationToken) =>
        Results.Ok(await products.GetAsync(id, false, cancellationToken));

    private static async Task<IResult> GetAdminProduct(
        Guid id, ProductService products, CancellationToken cancellationToken) =>
        Results.Ok(await products.GetAsync(id, true, cancellationToken));

    private static async Task<IResult> CreateProduct(
        CreateProductRequest request, ProductService products, CancellationToken cancellationToken)
    {
        var product = await products.CreateAsync(request, cancellationToken);
        var route = product.IsActive ? "/api/products" : "/api/admin/products";
        return Results.Created($"{route}/{product.Id}", product);
    }

    private static async Task<IResult> UpdateProduct(
        Guid id, UpdateProductRequest request, ProductService products, CancellationToken cancellationToken) =>
        Results.Ok(await products.UpdateAsync(id, request, cancellationToken));

    private static async Task<IResult> DeleteProduct(
        Guid id, string rowVersion, ProductService products, CancellationToken cancellationToken)
    {
        await products.DeactivateAsync(id, rowVersion, cancellationToken);
        return Results.NoContent();
    }
}

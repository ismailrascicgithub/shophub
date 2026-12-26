using ShopHub.Inventory.Application.Features.Stock;
namespace ShopHub.Inventory.Features.Stock;
using ShopHub.Common.Authentication;

public static class StockEndpoints
{
    public static IEndpointRouteBuilder MapStockEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/inventory")
            .WithTags("Inventory")
            .AddEndpointFilter<StockErrorFilter>();

        group.MapGet("/", GetAll)
            .RequireAuthorization(ShopHubPolicies.Admin)
            .WithName("GetInventory")
            .WithSummary("Get paginated inventory")
            .Produces<StockListResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(401)
            .ProducesProblem(403);

        group.MapGet("/{productId:guid}", GetStock)
            .RequireAuthorization(ShopHubPolicies.Admin)
            .WithName("GetProductStock")
            .WithSummary("Get stock details for a product")
            .Produces<StockResponse>()
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(404);

        group.MapPut("/{productId:guid}", UpdateStock)
            .RequireAuthorization(ShopHubPolicies.Admin)
            .WithName("UpdateProductStock")
            .WithSummary("Create or update available stock")
            .Produces<StockResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .ProducesProblem(503);

        group.MapGet(
                "/availability/{productId:guid}",
                GetAvailability)
            .AllowAnonymous()
            .WithName("GetProductAvailability")
            .WithSummary("Get available product quantity")
            .Produces<StockAvailabilityResponse>()
            .ProducesValidationProblem();

        return app;
    }

    private static async Task<IResult> GetAll(
        StockService stockService,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = 20)
    {
        var result = await stockService.GetAllAsync(
            page,
            pageSize,
            cancellationToken);

        return Results.Ok(result);
    }

    private static async Task<IResult> GetStock(
        Guid productId,
        StockService stockService,
        CancellationToken cancellationToken)
    {
        var result = await stockService.GetAsync(
            productId,
            cancellationToken);

        return Results.Ok(result);
    }

    private static async Task<IResult> UpdateStock(
        Guid productId,
        UpdateStockRequest request,
        StockService stockService,
        CancellationToken cancellationToken)
    {
        var result = await stockService.UpdateAsync(
            productId,
            request,
            cancellationToken);

        return Results.Ok(result);
    }

    private static async Task<IResult> GetAvailability(
        Guid productId,
        StockService stockService,
        CancellationToken cancellationToken)
    {
        var result =
            await stockService.GetAvailabilityAsync(
                productId,
                cancellationToken);

        return Results.Ok(result);
    }
}

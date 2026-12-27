using ShopHub.Inventory.Application.Features.Stock;
using ShopHub.Inventory.Application.Features.Reservations;
using ShopHub.Inventory.Application.Features.Checkout;
using ShopHub.Inventory.Infrastructure.Messaging;
using ShopHub.Observability.Extensions;
using ShopHub.Inventory.Infrastructure.Persistence;
using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;
using ShopHub.Inventory.Features.Stock;
using ShopHub.Inventory.Infrastructure.Catalog;
using ShopHub.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddExceptionHandler<CatalogExceptionHandler>();

builder.AddShopHubLogging();

builder.AddShopHubTracing();

builder.AddServiceDefaults();

builder.AddShopHubCorrelation();

builder.AddInventoryPersistence();

builder.AddShopHubAuthentication();

builder.AddShopHubAuthorization();

builder.AddCatalogClient();

builder.Services.AddScoped<StockService>();

builder.Services.AddScoped<ReservationService>();

builder.Services.AddScoped<
    IInventoryCheckoutOperations,
    InventoryCheckoutOperations>();

builder.AddShopHubMessaging(
    MessagingParticipant.Inventory,
    typeof(ReserveStockHandler).Assembly);

var app = builder.Build();

app.UseShopHubCorrelation();

app.UseShopHubRequestLogging();

app.MapServiceDefaults();

app.UseAuthentication();

app.UseAuthorization();

app.MapGet("/", () => Results.Ok(new
{
    service = "ShopHub.Inventory",
    status = "Running"
}))
.WithName("GetServiceStatus")
.WithTags("System")
.WithSummary("Get the current service status");

app.MapStockEndpoints();

await app.InitializeInventoryDatabaseAsync();

app.Run();

using ShopHub.Observability.Extensions;
using ShopHub.Inventory.Infrastructure.Persistence;
using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;
using ShopHub.Persistence.Extensions;
using ShopHub.Inventory.Features.Stock;
using ShopHub.Inventory.Infrastructure.Catalog;
using ShopHub.Inventory.Features.Reservations;
using ShopHub.Inventory.Features.Checkout;
using ShopHub.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddExceptionHandler<CatalogExceptionHandler>();

builder.AddShopHubLogging();

builder.AddShopHubTracing();

builder.AddServiceDefaults();

builder.AddShopHubCorrelation();

builder.AddSqlServerPersistence<InventoryDbContext>(
    enableRetryOnFailure: false);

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
    typeof(InventoryDbContext).Assembly);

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
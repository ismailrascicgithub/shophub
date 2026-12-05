using ShopHub.Observability.Extensions;
using ShopHub.Inventory.Infrastructure.Persistence;
using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;
using ShopHub.Persistence.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddShopHubLogging();

builder.AddShopHubTracing();

builder.AddServiceDefaults();

builder.AddShopHubCorrelation();

builder.AddSqlServerPersistence<InventoryDbContext>();

builder.AddShopHubAuthentication();

builder.AddShopHubAuthorization();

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

await app.InitializeInventoryDatabaseAsync();

app.Run();




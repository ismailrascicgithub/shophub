using ShopHub.Inventory.Infrastructure.Persistence;
using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;
using ShopHub.Persistence.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddSqlServerPersistence<InventoryDbContext>();

builder.AddShopHubAuthentication();

builder.AddShopHubAuthorization();

var app = builder.Build();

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

app.Run();


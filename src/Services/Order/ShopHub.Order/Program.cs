using ShopHub.Observability.Extensions;
using ShopHub.Order.Infrastructure.Persistence;
using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;
using ShopHub.Persistence.Extensions;
using ShopHub.Order.Infrastructure.Clients;

var builder = WebApplication.CreateBuilder(args);

builder.AddShopHubLogging();

builder.AddShopHubTracing();

builder.AddServiceDefaults();

builder.AddShopHubCorrelation();

builder.AddSqlServerPersistence<OrderDbContext>();

builder.AddShopHubAuthentication();

builder.AddShopHubAuthorization();

builder.Services.AddOrderHttpClients(
    builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await app.ApplyDatabaseMigrationsAsync<OrderDbContext>();
}

app.UseShopHubCorrelation();

app.UseShopHubRequestLogging();

app.MapServiceDefaults();

app.UseAuthentication();

app.UseAuthorization();

app.MapGet("/", () => Results.Ok(new
{
    service = "ShopHub.Order",
    status = "Running"
}))
.WithName("GetServiceStatus")
.WithTags("System")
.WithSummary("Get the current service status");

app.Run();




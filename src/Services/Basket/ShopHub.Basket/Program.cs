using ShopHub.Observability.Extensions;
using ShopHub.Basket.Infrastructure.Persistence;
using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;
using ShopHub.Persistence.Extensions;
using ShopHub.Basket.Features.Baskets;
using ShopHub.Basket.Infrastructure.Catalog;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddExceptionHandler<CatalogExceptionHandler>();

builder.AddShopHubLogging();

builder.AddShopHubTracing();

builder.AddServiceDefaults();

builder.AddShopHubCorrelation();

builder.AddSqlServerPersistence<BasketDbContext>();

builder.AddShopHubAuthentication();

builder.AddShopHubAuthorization();

builder.Services.AddScoped<BasketService>();

builder.AddCatalogClient();

builder.Services.AddScoped<BasketResponseService>();

var app = builder.Build();

app.UseShopHubCorrelation();

app.UseShopHubRequestLogging();

app.MapServiceDefaults();

app.UseAuthentication();

app.UseAuthorization();

app.MapGet("/", () => Results.Ok(new
{
    service = "ShopHub.Basket",
    status = "Running"
}))
.WithName("GetServiceStatus")
.WithTags("System")
.WithSummary("Get the current service status");


app.MapBasketEndpoints();

await app.InitializeBasketDatabaseAsync();

app.Run();




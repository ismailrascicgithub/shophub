using ShopHub.Basket.Application.Features.Baskets;
using ShopHub.Basket.Features.Baskets;
using ShopHub.Basket.Infrastructure.Catalog;
using ShopHub.Basket.Infrastructure;
using ShopHub.Basket.Infrastructure.Messaging;
using ShopHub.Basket.Infrastructure.Persistence;
using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;
using ShopHub.Observability.Extensions;
using ShopHub.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddExceptionHandler<CatalogExceptionHandler>();

builder.AddShopHubLogging();

builder.AddShopHubTracing();

builder.AddServiceDefaults();

builder.AddShopHubCorrelation();

builder.AddBasketPersistence();

builder.AddShopHubAuthentication();

builder.AddShopHubAuthorization();

builder.AddCatalogClient();

builder.Services.AddHttpClient<IStockClient, StockClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Inventory:BaseUrl"]
        ?? throw new InvalidOperationException("Inventory BaseUrl is required."));
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddScoped<BasketService>();

builder.Services.AddScoped<BasketResponseService>();

builder.AddShopHubMessaging(
    MessagingParticipant.Basket,
    typeof(OrderConfirmedHandler).Assembly);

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
.WithSummary("Get the current service status")
.AllowAnonymous();

app.MapBasketEndpoints();

await app.InitializeBasketDatabaseAsync();

app.Run();

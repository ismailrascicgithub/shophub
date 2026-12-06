using ShopHub.Basket.Features.Baskets;
using ShopHub.Basket.Infrastructure.Catalog;
using ShopHub.Basket.Infrastructure.Persistence;
using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;
using ShopHub.Observability.Extensions;
using ShopHub.Persistence.Extensions;
using ShopHub.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddExceptionHandler<CatalogExceptionHandler>();

builder.AddShopHubLogging();

builder.AddShopHubTracing();

builder.AddServiceDefaults();

builder.AddShopHubCorrelation();

builder.AddSqlServerPersistence<BasketDbContext>(
    enableRetryOnFailure: false); ;

builder.AddShopHubAuthentication();

builder.AddShopHubAuthorization();

builder.AddCatalogClient();

builder.Services.AddScoped<BasketService>();

builder.Services.AddScoped<BasketResponseService>();

builder.AddShopHubMessaging(
    MessagingParticipant.Basket,
    typeof(BasketDbContext).Assembly);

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
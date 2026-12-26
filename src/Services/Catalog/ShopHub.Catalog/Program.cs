using ShopHub.Catalog.Infrastructure.Persistence;
using ShopHub.Catalog.Application.Features.Products;
using ShopHub.Catalog.Application.Features.Categories;
using ShopHub.Observability.Extensions;
using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;

using ShopHub.Catalog.Features.Categories;
using ShopHub.Catalog.Features.Products;

using ShopHub.Catalog.Infrastructure.Persistence.Seed;

var builder = WebApplication.CreateBuilder(args);

builder.AddShopHubLogging();

builder.AddShopHubTracing();

builder.AddServiceDefaults();

builder.AddShopHubCorrelation();

builder.AddCatalogPersistence();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<CategoryService>();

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
    service = "ShopHub.Catalog",
    status = "Running"
}))
.WithName("GetServiceStatus")
.WithTags("System")
.WithSummary("Get the current service status");

app.MapCategoryEndpoints();
app.MapProductEndpoints();

await app.InitializeCatalogDatabaseAsync();

app.Run();




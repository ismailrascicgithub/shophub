using ShopHub.Observability.Extensions;
using ShopHub.Payment.Infrastructure.Persistence;
using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;
using ShopHub.Persistence.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddShopHubLogging();

builder.AddShopHubTracing();

builder.AddServiceDefaults();

builder.AddShopHubCorrelation();

builder.AddSqlServerPersistence<PaymentDbContext>();

builder.AddShopHubAuthentication();

builder.AddShopHubAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await app.ApplyDatabaseMigrationsAsync<PaymentDbContext>();
}

app.UseShopHubCorrelation();

app.UseShopHubRequestLogging();

app.MapServiceDefaults();

app.UseAuthentication();

app.UseAuthorization();

app.MapGet("/", () => Results.Ok(new
{
    service = "ShopHub.Payment",
    status = "Running"
}))
.WithName("GetServiceStatus")
.WithTags("System")
.WithSummary("Get the current service status");

app.Run();




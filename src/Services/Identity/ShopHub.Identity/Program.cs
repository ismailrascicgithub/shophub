using ShopHub.Observability.Extensions;
using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;
using ShopHub.Identity.Features.Profile;
using ShopHub.Identity.Infrastructure.Persistence;
using ShopHub.Persistence.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddShopHubLogging();

builder.AddShopHubTracing();

builder.AddServiceDefaults();

builder.AddShopHubCorrelation();

builder.AddSqlServerPersistence<IdentityDbContext>();

builder.AddShopHubAuthentication();

builder.AddShopHubAuthorization();

builder.Services.AddProfileFeature();

var app = builder.Build();

app.UseShopHubCorrelation();

app.UseShopHubRequestLogging();

if (app.Environment.IsDevelopment())
{
    await app.ApplyDatabaseMigrationsAsync<IdentityDbContext>();
}

app.MapServiceDefaults();

app.UseAuthentication();

app.UseAuthorization();

app.MapGet("/", () => Results.Ok(new
{
    service = "ShopHub.Identity",
    status = "Running"
}))
.WithName("GetServiceStatus")
.WithTags("System")
.WithSummary("Get the current service status")
.AllowAnonymous();

app.MapProfileEndpoints();

app.Run();




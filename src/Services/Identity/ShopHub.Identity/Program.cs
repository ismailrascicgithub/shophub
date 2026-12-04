using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;
using ShopHub.Identity.Features.Profile;
using ShopHub.Identity.Infrastructure.Persistence;
using ShopHub.Persistence.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddSqlServerPersistence<IdentityDbContext>();

builder.AddShopHubAuthentication();

builder.AddShopHubAuthorization();

builder.Services.AddProfileFeature();

var app = builder.Build();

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
using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddShopHubAuthentication();

builder.AddShopHubAuthorization();

builder.Services
    .AddReverseProxy()
    .LoadFromConfig(
        builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();

app.MapServiceDefaults();

app.MapGet("/", () => Results.Ok(new
{
    service = "ShopHub.Gateway",
    status = "Running"
}))
.WithName("GetGatewayStatus")
.WithTags("System")
.WithSummary("Get the current gateway status")
.AllowAnonymous();

app.MapReverseProxy();

app.Run();
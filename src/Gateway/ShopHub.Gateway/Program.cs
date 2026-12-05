using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;
using ShopHub.Gateway.Configuration;
using ShopHub.Gateway.Extensions;
using ShopHub.Observability.Extensions;


var builder = WebApplication.CreateBuilder(args);

builder.AddShopHubLogging();

builder.AddShopHubTracing();

builder.AddServiceDefaults();

builder.AddShopHubCorrelation();

builder.AddShopHubAuthentication();

builder.AddShopHubAuthorization();

builder.AddGatewayCors();

builder.AddShopHubReverseProxy();

var app = builder.Build();

app.UseShopHubCorrelation();

app.UseShopHubRequestLogging();

app.UseRouting();

app.UseCors(GatewayCorsPolicies.Frontend);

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

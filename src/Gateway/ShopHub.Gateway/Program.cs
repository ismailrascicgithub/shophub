using ShopHub.Common.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services
    .AddReverseProxy()
    .LoadFromConfig(
        builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.MapServiceDefaults();

app.MapGet("/", () => Results.Ok(new
{
    service = "ShopHub.Gateway",
    status = "Running"
}))
.WithName("GetGatewayStatus")
.WithTags("System")
.WithSummary("Get the API gateway status");

app.MapReverseProxy();

app.Run();
using ShopHub.Common.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

var app = builder.Build();

app.MapServiceDefaults();

app.MapGet("/", () => Results.Ok(new
{
    service = "ShopHub.Identity",
    status = "Running"
}));

app.Run();

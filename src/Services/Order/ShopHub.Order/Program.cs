using ShopHub.Order.Infrastructure.Persistence;
using ShopHub.Common.Extensions;
using ShopHub.Persistence.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddSqlServerPersistence<OrderDbContext>();

var app = builder.Build();

app.MapServiceDefaults();

app.MapGet("/", () => Results.Ok(new
{
    service = "ShopHub.Order",
    status = "Running"
}))
.WithName("GetServiceStatus")
.WithTags("System")
.WithSummary("Get the current service status");

app.Run();

using ShopHub.Observability.Extensions;
using ShopHub.Order.Infrastructure.Persistence;
using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;
using ShopHub.Persistence.Extensions;
using ShopHub.Order.Infrastructure.Clients;
using ShopHub.Order.Features.Orders;
using ShopHub.Order.Features.Checkout;
using ShopHub.Messaging;
using ShopHub.Order.Features.AdminOrders;

var builder = WebApplication.CreateBuilder(args);

builder.AddShopHubLogging();

builder.AddShopHubTracing();

builder.AddServiceDefaults();

builder.AddShopHubCorrelation();

builder.AddSqlServerPersistence<OrderDbContext>(
    enableRetryOnFailure: false); ;

builder.AddShopHubAuthentication();

builder.AddShopHubAuthorization();

builder.Services.AddOrderHttpClients(
    builder.Configuration);

builder.Services.AddOrderFeatures();

builder.Services.AddScoped<CheckoutOrchestrator>();

builder.AddShopHubMessaging(
    MessagingParticipant.Order,
    typeof(OrderDbContext).Assembly);
builder.Services.AddHostedService<CheckoutRecoveryService>();
builder.Services.AddScoped<CheckoutRetry>();
var recoveryConfiguration = builder.Configuration.GetSection(CheckoutRecoveryOptions.SectionName);
builder.Services.AddOptions<CheckoutRecoveryOptions>()
    .Bind(recoveryConfiguration.Exists()
        ? recoveryConfiguration
        : builder.Configuration.GetSection("StockCommitRecovery"))
    .Validate(options => options.MaxAutomaticAttempts > 0 &&
                         options.ScanInterval > TimeSpan.Zero &&
                         options.RetryDelay > TimeSpan.Zero)
    .ValidateOnStart();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await app.ApplyDatabaseMigrationsAsync<OrderDbContext>();
}

app.UseShopHubCorrelation();

app.UseShopHubRequestLogging();

app.MapServiceDefaults();

app.UseAuthentication();

app.UseAuthorization();

app.MapGet("/", () => Results.Ok(new
{
    service = "ShopHub.Order",
    status = "Running"
}))
.WithName("GetServiceStatus")
.WithTags("System")
.WithSummary("Get the current service status");

app.MapOrderEndpoints();

app.MapAdminOrderEndpoints();

app.Run();




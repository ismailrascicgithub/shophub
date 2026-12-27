using ShopHub.Order.Infrastructure.Features.Checkout;
using ShopHub.Order.Application.Features.Checkout;
using Microsoft.Extensions.Options;
using ShopHub.Order.Application;
using ShopHub.Observability.Extensions;
using ShopHub.Order.Infrastructure.Persistence;
using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;
using ShopHub.Persistence.Extensions;
using ShopHub.Order.Infrastructure.Clients;
using ShopHub.Order.Features.Orders;
using ShopHub.Messaging;
using ShopHub.Order.Features.AdminOrders;

var builder = WebApplication.CreateBuilder(args);

builder.AddShopHubLogging();

builder.AddShopHubTracing();

builder.AddServiceDefaults();

builder.AddShopHubCorrelation();

builder.AddSqlServerPersistence<OrderDbContext>(
    enableRetryOnFailure: false);

builder.Services.AddScoped<OrderSession>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<ICheckoutSagaRepository, CheckoutSagaRepository>();
builder.Services.AddScoped<IIntegrationEventPublisher, IntegrationEventPublisher>();
builder.Services.AddScoped<IUnitOfWork, OrderUnitOfWork>();
builder.Services.AddScoped<IOrderReader, OrderReadStore>();
builder.Services.AddScoped<OrderQueries>();

builder.AddShopHubAuthentication();

builder.AddShopHubAuthorization();

builder.Services.AddOrderHttpClients(
    builder.Configuration);

builder.Services.AddOrderFeatures();

builder.Services.AddScoped<CheckoutOrchestrator>();

builder.AddShopHubMessaging(
    MessagingParticipant.Order,
    typeof(CheckoutMessageHandler).Assembly);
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
builder.Services.AddSingleton(services => services.GetRequiredService<IOptions<CheckoutRecoveryOptions>>().Value);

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

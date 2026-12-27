using ShopHub.Payment.Application.Features.Payments.ProcessPayment;
using ShopHub.Payment.Application.Features.Payments.GetPayment;
using ShopHub.Payment.Infrastructure.Messaging;
using ShopHub.Observability.Extensions;
using ShopHub.Payment.Infrastructure.Persistence;
using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;
using ShopHub.Payment.Infrastructure.Payments;
using ShopHub.Payment.Features.Payments;
using ShopHub.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.AddShopHubLogging();

builder.AddShopHubTracing();

builder.AddServiceDefaults();

builder.AddShopHubCorrelation();

builder.AddPaymentPersistence();

builder.AddShopHubAuthentication();

builder.AddShopHubAuthorization();

builder.AddPaymentSimulation();
builder.Services.AddScoped<PaymentProcessor>();
builder.Services.AddScoped<GetPaymentQuery>();

builder.AddShopHubMessaging(
    MessagingParticipant.Payment,
    typeof(ProcessPaymentHandler).Assembly);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await app.ApplyPaymentMigrationsAsync();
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

app.MapPaymentEndpoints();
app.Run();




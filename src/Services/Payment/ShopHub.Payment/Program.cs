using ShopHub.Observability.Extensions;
using ShopHub.Payment.Infrastructure.Persistence;
using ShopHub.Common.Authentication;
using ShopHub.Common.Extensions;
using ShopHub.Persistence.Extensions;
using ShopHub.Payment.Infrastructure.Payments;
using ShopHub.Payment.Features.Payments.ProcessPayment;
using ShopHub.Payment.Features.Payments;
using ShopHub.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.AddShopHubLogging();

builder.AddShopHubTracing();

builder.AddServiceDefaults();

builder.AddShopHubCorrelation();

builder.AddSqlServerPersistence<PaymentDbContext>(
    enableRetryOnFailure: false); ;

builder.AddShopHubAuthentication();

builder.AddShopHubAuthorization();

builder.Services
    .AddOptions<PaymentSimulationOptions>()
    .Bind(builder.Configuration.GetSection(
        PaymentSimulationOptions.SectionName))
    .Validate(
        options => options.DelayMilliseconds is >= 0 and <= 10000,
        "Payment simulation delay must be between 0 and 10000 ms.")
    .ValidateOnStart();

builder.Services.AddSingleton<
    IPaymentProvider,
    SimulatedPaymentProvider>();

builder.Services.AddScoped<PaymentProcessor>();

builder.AddShopHubMessaging(
    MessagingParticipant.Payment,
    typeof(PaymentDbContext).Assembly);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await app.ApplyDatabaseMigrationsAsync<PaymentDbContext>();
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




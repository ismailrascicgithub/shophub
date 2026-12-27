using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShopHub.Payment.Application.Provider;
using ShopHub.Payment.Infrastructure.Persistence;

namespace ShopHub.Payment.Infrastructure.Payments;

public static class PaymentSimulationExtensions
{
    public static void AddPaymentSimulation(this WebApplicationBuilder builder)
    {
        builder.Services.AddOptions<PaymentSimulationOptions>()
            .Bind(builder.Configuration.GetSection(PaymentSimulationOptions.SectionName))
            .Validate(
                options => options.DelayMilliseconds is >= 0 and <= 10000,
                "Payment simulation delay must be between 0 and 10000 ms.")
            .ValidateOnStart();

        builder.Services.AddOptions<PaymentProcessingOptions>()
            .Bind(builder.Configuration.GetSection("PaymentProcessing"))
            .Validate(o => o.ProviderTimeout > TimeSpan.Zero &&
                o.ProviderTimeout < o.PendingTimeout && o.PendingTimeout <= TimeSpan.FromDays(1),
                "Payment timeouts must satisfy 0 < ProviderTimeout < PendingTimeout <= 1 day.")
            .ValidateOnStart();
        builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<PaymentProcessingOptions>>().Value);
        builder.Services.AddSingleton(TimeProvider.System);

        // The simulator opens a separate context per call, outside the message handler's transaction.
        var database = new DbContextOptionsBuilder<PaymentDbContext>()
            .UseSqlServer(builder.Configuration.GetConnectionString("Database"))
            .Options;
        builder.Services.AddSingleton<IPaymentProvider>(services => new SimulatedPaymentProvider(
            database,
            services.GetRequiredService<IOptions<PaymentSimulationOptions>>(),
            services.GetRequiredService<ILogger<SimulatedPaymentProvider>>()));
    }
}

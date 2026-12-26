using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using ShopHub.Payment.Application.Provider;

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
        builder.Services.AddSingleton(sp => sp.GetRequiredService<
            Microsoft.Extensions.Options.IOptions<PaymentProcessingOptions>>().Value);
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<IPaymentProvider, SimulatedPaymentProvider>();
    }
}

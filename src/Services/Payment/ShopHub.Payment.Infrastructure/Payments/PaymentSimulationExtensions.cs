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

        builder.Services.AddSingleton<IPaymentProvider, SimulatedPaymentProvider>();
    }
}

using ShopHub.Payment.Application.Features.Payments.Shared;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using ShopHub.Persistence.Extensions;

namespace ShopHub.Payment.Infrastructure.Persistence;

public static class PaymentPersistenceExtensions
{
    public static void AddPaymentPersistence(this WebApplicationBuilder builder)
    {
        builder.AddSqlServerPersistence<PaymentDbContext>(enableRetryOnFailure: false);
        builder.Services.AddScoped<IPaymentStore, PaymentStore>();
    }

    public static Task ApplyPaymentMigrationsAsync(this WebApplication app) =>
        app.ApplyDatabaseMigrationsAsync<PaymentDbContext>();
}

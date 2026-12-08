using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using ShopHub.Basket.Features.Baskets;
using ShopHub.Basket.Features.Checkout;
using ShopHub.Persistence.Extensions;

namespace ShopHub.Basket.Infrastructure.Persistence;

public static class BasketPersistenceExtensions
{
    public static void AddBasketPersistence(this WebApplicationBuilder builder)
    {
        builder.AddSqlServerPersistence<BasketDbContext>(enableRetryOnFailure: false);
        builder.Services.AddScoped<IBasketRepository, BasketRepository>();
        builder.Services.AddScoped<IConfirmedCheckoutStore, ConfirmedCheckoutStore>();
    }
}

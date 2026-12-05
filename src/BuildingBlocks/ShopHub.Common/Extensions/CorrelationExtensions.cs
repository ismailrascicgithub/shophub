using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using ShopHub.Common.Correlation;
using ShopHub.Common.Middleware;

namespace ShopHub.Common.Extensions;

public static class CorrelationExtensions
{
    public static WebApplicationBuilder AddShopHubCorrelation(
        this WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<CorrelationContext>();

        builder.Services.AddHttpContextAccessor();

        builder.Services
            .AddTransient<CorrelationIdHandler>();

        return builder;
    }

    public static WebApplication UseShopHubCorrelation(
        this WebApplication app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();

        return app;
    }
}
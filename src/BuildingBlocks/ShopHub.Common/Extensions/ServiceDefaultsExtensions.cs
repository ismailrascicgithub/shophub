using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using ShopHub.Common.Errors;

namespace ShopHub.Common.Extensions;

public static class ServiceDefaultsExtensions
{
    public static WebApplicationBuilder AddServiceDefaults(
        this WebApplicationBuilder builder)
    {
        builder.Services.AddHealthChecks();

        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

        builder.Services.AddProblemDetails();

        return builder;
    }

    public static WebApplication MapServiceDefaults(
        this WebApplication app)
    {
        app.UseExceptionHandler();

        app.MapHealthChecks("/health");

        return app;
    }
}
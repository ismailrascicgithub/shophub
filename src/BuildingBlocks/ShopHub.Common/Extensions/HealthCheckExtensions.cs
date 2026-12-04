using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using ShopHub.Common.Health;

namespace ShopHub.Common.Extensions;

public static class HealthCheckExtensions
{
    public static WebApplicationBuilder AddDefaultHealthChecks(
        this WebApplicationBuilder builder)
    {
        builder.Services
            .AddHealthChecks()
            .AddCheck(
                "self",
                () => HealthCheckResult.Healthy(),
                tags: ["live"]);

        return builder;
    }

    public static WebApplication MapDefaultHealthChecks(
        this WebApplication app)
    {
        app.MapHealthChecks(
            "/health/live",
            new HealthCheckOptions
            {
                Predicate = check =>
                    check.Tags.Contains("live"),

                ResponseWriter =
                    HealthCheckResponseWriter.WriteResponseAsync
            });

        app.MapHealthChecks(
            "/health/ready",
            new HealthCheckOptions
            {
                Predicate = check =>
                    check.Tags.Contains("ready"),

                ResponseWriter =
                    HealthCheckResponseWriter.WriteResponseAsync
            });

        app.MapHealthChecks(
            "/health",
            new HealthCheckOptions
            {
                ResponseWriter =
                    HealthCheckResponseWriter.WriteResponseAsync
            });

        return app;
    }
}
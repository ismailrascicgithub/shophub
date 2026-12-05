using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Formatting.Compact;
using ShopHub.Observability.Logging;

namespace ShopHub.Observability.Extensions;

public static class LoggingExtensions
{
    public static WebApplicationBuilder AddShopHubLogging(
        this WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders();

        builder.Host.UseSerilog(
            (context, services, configuration) =>
            {
                configuration
                    .ReadFrom.Configuration(
                        context.Configuration)
                    .ReadFrom.Services(services)
                    .Enrich.FromLogContext()
                    .Enrich.WithProperty(
                        "ServiceName",
                        context.HostingEnvironment.ApplicationName)
                    .Enrich.WithProperty(
                        "Environment",
                        context.HostingEnvironment.EnvironmentName)
                    .Enrich.With<ActivityEnricher>()
                    .Enrich.With<LogLevelEnricher>()
                    .WriteTo.Console(
                        new RenderedCompactJsonFormatter());
            });

        return builder;
    }
}
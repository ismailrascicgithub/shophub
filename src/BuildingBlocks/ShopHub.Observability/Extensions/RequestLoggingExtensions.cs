using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Serilog;
using Serilog.Events;

namespace ShopHub.Observability.Extensions;

public static class RequestLoggingExtensions
{
    public static WebApplication UseShopHubRequestLogging(
        this WebApplication app)
    {
        app.UseSerilogRequestLogging(options =>
        {
            options.MessageTemplate =
                "HTTP {RequestMethod} {RouteTemplate} " +
                "responded {StatusCode} " +
                "in {Elapsed:0.0000} ms";

            options.GetLevel = GetLogLevel;

            options.EnrichDiagnosticContext =
                (diagnosticContext, httpContext) =>
                {
                    var endpoint = httpContext.GetEndpoint();

                    var routeTemplate =
                        (endpoint as RouteEndpoint)?
                            .RoutePattern.RawText
                        ?? "unmatched";

                    diagnosticContext.Set(
                        "EventType",
                        "HttpRequestCompleted");

                    diagnosticContext.Set(
                        "RouteTemplate",
                        routeTemplate);

                    diagnosticContext.Set(
                        "RequestProtocol",
                        httpContext.Request.Protocol);
                };
        });

        return app;
    }

    private static LogEventLevel GetLogLevel(
        HttpContext context,
        double elapsed,
        Exception? exception)
    {
        var statusCode = context.Response.StatusCode;

        if (exception is not null ||
            statusCode >= 500)
        {
            return LogEventLevel.Error;
        }

        if (statusCode >= 400)
        {
            return LogEventLevel.Warning;
        }

        if (context.Request.Path
            .StartsWithSegments("/health"))
        {
            return LogEventLevel.Verbose;
        }

        return LogEventLevel.Information;
    }
}
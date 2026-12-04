using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using ShopHub.Common.Errors;

namespace ShopHub.Common.Extensions;

public static class ServiceDefaultsExtensions
{
    public static WebApplicationBuilder AddServiceDefaults(
        this WebApplicationBuilder builder)
    {
        builder.AddDefaultHealthChecks();

        builder.AddServiceOpenApi();

        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

        builder.Services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Instance ??=
                    context.HttpContext.Request.Path;

                context.ProblemDetails.Extensions["traceId"] =
                    Activity.Current?.TraceId.ToString()
                    ?? context.HttpContext.TraceIdentifier;
            };
        });

        return builder;
    }

    public static WebApplication MapServiceDefaults(
        this WebApplication app)
    {
        app.UseExceptionHandler();

        app.UseStatusCodePages();

        app.MapDefaultHealthChecks();

        app.MapServiceOpenApi();

        return app;
    }
}
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Scalar.AspNetCore;

namespace ShopHub.Common.Extensions;

public static class OpenApiExtensions
{
    public static WebApplicationBuilder AddServiceOpenApi(
        this WebApplicationBuilder builder)
    {
        builder.Services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer(
                (document, context, cancellationToken) =>
                {
                    document.Info.Title =
                        builder.Environment.ApplicationName;

                    document.Info.Version = "v1";

                    document.Info.Description =
                        "ShopHub microservice HTTP API.";

                    return Task.CompletedTask;
                });
        });

        return builder;
    }

    public static WebApplication MapServiceOpenApi(
        this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return app;
        }

        app.MapOpenApi();

        app.MapScalarApiReference(options =>
        {
            options.WithTitle(
                $"{app.Environment.ApplicationName} API");
        });

        return app;
    }
}
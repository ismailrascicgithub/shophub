
using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Exporter;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using ShopHub.Observability.Tracing;

namespace ShopHub.Observability.Extensions;

public static class TracingExtensions
{
    public static WebApplicationBuilder AddShopHubTracing(
        this WebApplicationBuilder builder)
    {
        var options = builder.Configuration
            .GetSection(ObservabilityOptions.SectionName)
            .Get<ObservabilityOptions>()
            ?? new ObservabilityOptions();

        if (!options.TracingEnabled)
        {
            return builder;
        }

        if (!Uri.TryCreate(
                options.OtlpEndpoint,
                UriKind.Absolute,
                out var otlpEndpoint) ||
            (otlpEndpoint.Scheme != Uri.UriSchemeHttp &&
             otlpEndpoint.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(
                "The configured OTLP endpoint is invalid.");
        }

        if (options.SamplingRatio < 0 ||
            options.SamplingRatio > 1 ||
            !double.IsFinite(options.SamplingRatio))
        {
            throw new InvalidOperationException(
                "Sampling ratio must be between 0 and 1.");
        }

        Activity.DefaultIdFormat = ActivityIdFormat.W3C;

        Activity.ForceDefaultIdFormat = true;

        var serviceName =
            builder.Environment.ApplicationName;

        var environment =
            builder.Environment.EnvironmentName;

        builder.Services
            .AddOpenTelemetry()
            .ConfigureResource(resource =>
            {
                resource.AddService(
                    serviceName: serviceName,
                    serviceNamespace: "ShopHub");

                resource.AddAttributes(
                    new Dictionary<string, object>
                    {
                        ["deployment.environment.name"] =
                            environment
                    });
            })
            .WithTracing(tracing =>
            {
                tracing.SetSampler(
                    new ParentBasedSampler(
                        new TraceIdRatioBasedSampler(
                            options.SamplingRatio)));

                tracing.AddSource(
                    ShopHubActivitySource.Name);

                tracing.AddSource("Wolverine");

                tracing.AddAspNetCoreInstrumentation(
                    instrumentation =>
                    {
                        instrumentation.Filter =
                            context =>
                                !context.Request.Path
                                    .StartsWithSegments(
                                        "/health");

                        instrumentation.RecordException =
                            true;
                    });

                tracing.AddHttpClientInstrumentation();

                tracing.AddSqlClientInstrumentation();

                tracing.AddOtlpExporter(exporter =>
                {
                    exporter.Endpoint = otlpEndpoint;

                    exporter.Protocol =
                        OtlpExportProtocol.Grpc;
                });
            });

        return builder;
    }
}

using ShopHub.Gateway.Configuration;

namespace ShopHub.Gateway.Extensions;

public static class CorsExtensions
{
    public static WebApplicationBuilder AddGatewayCors(
        this WebApplicationBuilder builder)
    {
        var options = builder.Configuration
            .GetRequiredSection(CorsOptions.SectionName)
            .Get<CorsOptions>()
            ?? throw new InvalidOperationException(
                "CORS configuration is missing.");

        if (options.AllowedOrigins.Length == 0)
        {
            throw new InvalidOperationException(
                "At least one CORS origin must be configured.");
        }

        foreach (var origin in options.AllowedOrigins)
        {
            if (!Uri.TryCreate(
                    origin,
                    UriKind.Absolute,
                    out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp &&
                 uri.Scheme != Uri.UriSchemeHttps) ||
                !string.Equals(
                    origin,
                    uri.GetLeftPart(UriPartial.Authority),
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Invalid CORS origin '{origin}'.");
            }
        }

        builder.Services.AddCors(cors =>
        {
            cors.AddPolicy(
                GatewayCorsPolicies.Frontend,
                policy =>
                {
                    policy
                        .WithOrigins(options.AllowedOrigins)
                        .WithMethods(
                            "GET",
                            "POST",
                            "PUT",
                            "DELETE",
                            "OPTIONS")
                        .WithHeaders(
                            "Authorization",
                            "Content-Type",
                            "Accept",
                            "X-Correlation-Id")
                        .WithExposedHeaders(
                            "X-Correlation-Id",
                            "Location")
                        .SetPreflightMaxAge(
                            TimeSpan.FromMinutes(10));
                });
        });

        return builder;
    }
}
using ShopHub.Common.Authentication;

namespace ShopHub.Gateway.Extensions;

public static class ReverseProxyExtensions
{
    public static WebApplicationBuilder AddShopHubReverseProxy(
        this WebApplicationBuilder builder)
    {
        var proxyConfiguration =
            builder.Configuration.GetRequiredSection(
                "ReverseProxy");

        var routes = proxyConfiguration
            .GetRequiredSection("Routes")
            .GetChildren()
            .ToArray();

        if (routes.Length == 0)
        {
            throw new InvalidOperationException(
                "No reverse proxy routes are configured.");
        }

        var allowedPolicies = new HashSet<string>(
            StringComparer.Ordinal)
        {
            "anonymous",
            ShopHubPolicies.Customer,
            ShopHubPolicies.Admin
        };

        foreach (var route in routes)
        {
            var policy = route["AuthorizationPolicy"];

            if (string.IsNullOrWhiteSpace(policy))
            {
                throw new InvalidOperationException(
                    $"Proxy route '{route.Key}' " +
                    "does not define an authorization policy.");
            }

            if (!allowedPolicies.Contains(policy))
            {
                throw new InvalidOperationException(
                    $"Proxy route '{route.Key}' defines " +
                    $"an unsupported policy '{policy}'.");
            }

            var methods = route
                .GetSection("Match:Methods")
                .GetChildren()
                .ToArray();

            if (methods.Length == 0)
            {
                throw new InvalidOperationException(
                    $"Proxy route '{route.Key}' " +
                    "does not define allowed HTTP methods.");
            }
        }

        builder.Services
            .AddReverseProxy()
            .LoadFromConfig(proxyConfiguration);

        return builder;
    }
}
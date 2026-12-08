using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ShopHub.Inventory.Application.Catalog;

namespace ShopHub.Inventory.Infrastructure.Catalog;

public static class CatalogClientExtensions
{
    public static WebApplicationBuilder AddCatalogClient(
        this WebApplicationBuilder builder)
    {
        var baseUrl =
            builder.Configuration["Services:Catalog:BaseUrl"];

        if (!Uri.TryCreate(
                baseUrl,
                UriKind.Absolute,
                out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp &&
             uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(
                "Catalog BaseUrl must be a valid HTTP or HTTPS URL.");
        }

        var timeoutSeconds =
            builder.Configuration.GetValue(
                "Services:Catalog:TimeoutSeconds",
                5);

        if (timeoutSeconds is < 1 or > 30)
        {
            throw new InvalidOperationException(
                "Catalog timeout must be between 1 and 30 seconds.");
        }

        builder.Services.AddHttpClient<ICatalogAvailability, CatalogClient>(
            client =>
            {
                client.BaseAddress = new Uri(
                    uri.AbsoluteUri.TrimEnd('/') + "/");

                client.Timeout =
                    TimeSpan.FromSeconds(timeoutSeconds);

                client.DefaultRequestHeaders.Accept
                    .ParseAdd("application/json");
            });

        return builder;
    }
}


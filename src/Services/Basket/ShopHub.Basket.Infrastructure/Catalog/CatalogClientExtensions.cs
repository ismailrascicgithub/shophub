using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ShopHub.Basket.Application.Catalog;

namespace ShopHub.Basket.Infrastructure.Catalog;

public static class CatalogClientExtensions
{
    public static WebApplicationBuilder AddCatalogClient(
        this WebApplicationBuilder builder)
    {
        builder.Services
            .AddOptions<CatalogClientOptions>()
            .Bind(builder.Configuration.GetSection(
                CatalogClientOptions.SectionName))
            .Validate(
                options =>
                    Uri.TryCreate(
                        options.BaseUrl,
                        UriKind.Absolute,
                        out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp ||
                     uri.Scheme == Uri.UriSchemeHttps),
                "Catalog BaseUrl must be a valid HTTP or HTTPS URL.")
            .Validate(
                options =>
                    options.TimeoutSeconds is >= 1 and <= 30,
                "Catalog timeout must be between 1 and 30 seconds.")
            .ValidateOnStart();

        builder.Services
            .AddHttpClient<ICatalogClient, CatalogClient>(
                (serviceProvider, client) =>
                {
                    var options = serviceProvider
                        .GetRequiredService<
                            IOptions<CatalogClientOptions>>()
                        .Value;

                    client.BaseAddress = new Uri(
                        options.BaseUrl.TrimEnd('/') + "/");

                    client.Timeout = TimeSpan.FromSeconds(
                        options.TimeoutSeconds);

                    client.DefaultRequestHeaders.Accept
                        .ParseAdd("application/json");
                });

        return builder;
    }
}

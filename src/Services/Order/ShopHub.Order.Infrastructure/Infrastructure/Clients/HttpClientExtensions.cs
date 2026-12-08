using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ShopHub.Order.Application.Clients;
namespace ShopHub.Order.Infrastructure.Clients;
using ShopHub.Common.Correlation;

public static class HttpClientExtensions
{
    public static IServiceCollection AddOrderHttpClients(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddHttpClient<IBasketClient, BasketClient>(client =>
        {
            client.BaseAddress = GetServiceAddress(
                configuration,
                "Services:Basket");

            client.Timeout = TimeSpan.FromSeconds(5);
        }).AddHttpMessageHandler<CorrelationIdHandler>();

        services.AddHttpClient<ICatalogClient, CatalogClient>(client =>
        {
            client.BaseAddress = GetServiceAddress(
                configuration,
                "Services:Catalog");

            client.Timeout = TimeSpan.FromSeconds(5);
        }).AddHttpMessageHandler<CorrelationIdHandler>();

        return services;
    }

    private static Uri GetServiceAddress(
        IConfiguration configuration,
        string key)
    {
        var address = configuration[key];

        if (string.IsNullOrWhiteSpace(address) ||
            !Uri.TryCreate(
                address.TrimEnd('/') + "/",
                UriKind.Absolute,
                out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp &&
             uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(
                $"Service address '{key}' is invalid.");
        }

        return uri;
    }
}
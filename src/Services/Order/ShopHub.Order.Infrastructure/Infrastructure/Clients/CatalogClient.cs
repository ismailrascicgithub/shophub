using Microsoft.Extensions.Logging;
using ShopHub.Order.Application.Clients;
using System.Net.Http.Json;
using ShopHub.Common.Exceptions;

namespace ShopHub.Order.Infrastructure.Clients;

public sealed class CatalogClient(
    HttpClient httpClient,
    ILogger<CatalogClient> logger) : ICatalogClient
{
    public async Task<IReadOnlyDictionary<Guid, CatalogProductResponse>> GetProductsAsync(
        Guid[] productIds,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                "api/products/batch",
                productIds,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Catalog batch request returned {StatusCode}",
                    (int)response.StatusCode);

                throw new DependencyUnavailableException(
                    "Unable to retrieve product information.");
            }

            var products = await response.Content
                .ReadFromJsonAsync<CatalogProductResponse[]>(
                    cancellationToken);

            var requestedIds = productIds.ToHashSet();
            var byId = new Dictionary<Guid, CatalogProductResponse>();
            if (products is null)
            {
                throw new DependencyUnavailableException(
                    "Catalog Service returned invalid product data.");
            }

            foreach (var product in products)
            {
                if (product is null || !requestedIds.Contains(product.Id) ||
                    string.IsNullOrWhiteSpace(product.Name) || product.Price < 0 ||
                    !byId.TryAdd(product.Id, product))
                {
                    throw new DependencyUnavailableException(
                        "Catalog Service returned invalid product data.");
                }
            }

            foreach (var id in productIds)
            {
                if (!byId.TryGetValue(id, out var product) || !product.IsActive)
                {
                    throw new BusinessRuleException($"Product '{id}' is no longer available.");
                }
            }

            return byId;
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(
                exception,
                "Catalog Service is unavailable");

            throw new DependencyUnavailableException(
                "Catalog Service is temporarily unavailable.");
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            throw new DependencyUnavailableException(
                "Catalog Service request timed out.");
        }
        catch (System.Text.Json.JsonException exception)
        {
            logger.LogWarning(
                exception,
                "Invalid Catalog Service response");

            throw new DependencyUnavailableException(
                "Catalog Service returned an invalid response.");
        }
    }
}

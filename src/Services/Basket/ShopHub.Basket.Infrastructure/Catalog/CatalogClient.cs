using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ShopHub.Basket.Application.Catalog;

namespace ShopHub.Basket.Infrastructure.Catalog;

public sealed class CatalogClient(
    HttpClient httpClient,
    ILogger<CatalogClient> logger)
    : ICatalogClient
{
    public async Task<CatalogProductResponse?> GetProductAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await httpClient.GetAsync(
                $"api/products/{productId}",
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Catalog returned status {StatusCode} for product {ProductId}",
                    (int)response.StatusCode,
                    productId);

                throw new CatalogUnavailableException(
                    "Catalog Service is temporarily unavailable.");
            }

            var product = await response.Content
                .ReadFromJsonAsync<CatalogProductResponse>(
                    cancellationToken: cancellationToken);

            if (product is null ||
                product.Id != productId ||
                string.IsNullOrWhiteSpace(product.Name) ||
                product.Price <= 0 ||
                product.Price > 9999999999999999.99m)
            {
                throw new CatalogUnavailableException(
                    "Catalog Service returned an invalid product response.");
            }

            return product.IsActive
                ? product
                : null;
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(
                exception,
                "Catalog request failed for product {ProductId}",
                productId);

            throw new CatalogUnavailableException(
                "Catalog Service is temporarily unavailable.",
                exception);
        }
        catch (OperationCanceledException exception)
            when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(
                exception,
                "Catalog request timed out for product {ProductId}",
                productId);

            throw new CatalogUnavailableException(
                "Catalog Service did not respond in time.",
                exception);
        }
        catch (JsonException exception)
        {
            logger.LogWarning(
                exception,
                "Catalog returned invalid JSON for product {ProductId}",
                productId);

            throw new CatalogUnavailableException(
                "Catalog Service returned an invalid response.",
                exception);
        }
        catch (NotSupportedException exception)
        {
            throw new CatalogUnavailableException(
                "Catalog Service returned an unsupported response.",
                exception);
        }
    }
}

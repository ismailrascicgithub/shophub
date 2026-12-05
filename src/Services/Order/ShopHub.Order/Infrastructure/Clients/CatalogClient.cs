using System.Net;
using System.Net.Http.Json;
using ShopHub.Common.Exceptions;

namespace ShopHub.Order.Infrastructure.Clients;

public sealed class CatalogClient(
    HttpClient httpClient,
    ILogger<CatalogClient> logger)
{
    public async Task<CatalogProductResponse> GetProductAsync(
        Guid productId,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(
                $"api/products/{productId}",
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new BusinessRuleException(
                    $"Product '{productId}' is no longer available.");
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Catalog Service returned {StatusCode} " +
                    "for product {ProductId}",
                    (int)response.StatusCode,
                    productId);

                throw new DependencyUnavailableException(
                    "Unable to retrieve product information.");
            }

            var product = await response.Content
                .ReadFromJsonAsync<CatalogProductResponse>(
                    cancellationToken);

            if (product is null ||
                product.Id != productId ||
                string.IsNullOrWhiteSpace(product.Name) ||
                product.Price < 0)
            {
                throw new DependencyUnavailableException(
                    "Catalog Service returned invalid product data.");
            }

            if (!product.IsActive)
            {
                throw new BusinessRuleException(
                    $"Product '{productId}' is no longer active.");
            }

            return product;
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
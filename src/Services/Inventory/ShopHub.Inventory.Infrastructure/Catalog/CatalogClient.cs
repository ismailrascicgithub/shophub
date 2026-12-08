using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ShopHub.Inventory.Application.Catalog;

namespace ShopHub.Inventory.Infrastructure.Catalog;

public sealed class CatalogClient(
    HttpClient httpClient) : ICatalogAvailability
{
    public async Task<bool> IsProductAvailableAsync(
        Guid productId,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response =
                await httpClient.GetAsync(
                    $"api/products/{productId}",
                    cancellationToken);

            if (response.StatusCode ==
                HttpStatusCode.NotFound)
            {
                return false;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new CatalogUnavailableException();
            }

            var product = await response.Content
                .ReadFromJsonAsync<CatalogProduct>(
                    cancellationToken: cancellationToken);

            if (product is null ||
                product.Id != productId)
            {
                throw new CatalogUnavailableException();
            }

            return product.IsActive;
        }
        catch (HttpRequestException exception)
        {
            throw new CatalogUnavailableException(
                exception);
        }
        catch (OperationCanceledException exception)
            when (!cancellationToken.IsCancellationRequested)
        {
            throw new CatalogUnavailableException(
                exception);
        }
        catch (JsonException exception)
        {
            throw new CatalogUnavailableException(
                exception);
        }
        catch (NotSupportedException exception)
        {
            throw new CatalogUnavailableException(
                exception);
        }
    }

    private sealed record CatalogProduct(
        Guid Id,
        bool IsActive);
}

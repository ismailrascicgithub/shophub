using System.Net.Http.Json;
using System.Text.Json;
using ShopHub.Basket.Application.Features.Baskets;

namespace ShopHub.Basket.Infrastructure;

public sealed class StockClient(HttpClient http) : IStockClient
{
    private sealed record Availability(Guid ProductId, int? AvailableQuantity);

    public async Task<int> GetAvailableAsync(Guid productId, CancellationToken cancellationToken)
    {
        try
        {
            var stock = await http.GetFromJsonAsync<Availability>(
                $"api/inventory/availability/{productId}", cancellationToken);
            if (stock?.ProductId != productId || stock.AvailableQuantity is not >= 0)
                throw new JsonException("Invalid inventory response.");
            return stock.AvailableQuantity.Value;
        }
        catch (Exception error) when (error is HttpRequestException or JsonException ||
            error is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            throw new StockUnavailableException(error);
        }
    }
}

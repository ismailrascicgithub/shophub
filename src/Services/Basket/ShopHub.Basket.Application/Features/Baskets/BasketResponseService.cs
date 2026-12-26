using ShopHub.Basket.Application.Catalog;

namespace ShopHub.Basket.Application.Features.Baskets;

public sealed class BasketResponseService(
    IBasketRepository repository,
    ICatalogClient catalogClient)
{
    public async Task<BasketResponse> GetAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var basket = await repository.GetAsync(userId, cancellationToken);
        if (basket is null)
        {
            return BasketResponse.Empty();
        }

        var items = basket.Items
            .OrderBy(x => x.ProductId)
            .ToArray();

        var responses =
            new BasketItemResponse[items.Length];

        await Parallel.ForEachAsync(
            Enumerable.Range(0, items.Length),
            new ParallelOptions
            {
                MaxDegreeOfParallelism = 5,
                CancellationToken = cancellationToken
            },
            async (index, token) =>
            {
                var item = items[index];

                var product =
                    await catalogClient.GetProductAsync(
                        item.ProductId,
                        token);

                responses[index] =
                    new BasketItemResponse(
                        item.Id,
                        item.ProductId,
                        product?.Name,
                        product?.Sku,
                        product?.ImageUrl,
                        product?.Price,
                        item.Quantity,
                        product is null
                            ? null
                            : product.Price * item.Quantity,
                        product is not null);
            });

        return new BasketResponse(
            basket.Id,
            responses,
            responses.Sum(x => x.Quantity),
            responses.Length,
            responses.Count(x => !x.IsAvailable),
            responses.Sum(x => x.LineTotal ?? 0m),
            "BAM",
            basket.CreatedAt,
            basket.UpdatedAt,
            Convert.ToHexString(basket.RowVersion));
    }
}

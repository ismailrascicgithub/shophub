using ShopHub.Basket.Application.Catalog;
using ShopHub.Basket.Domain;
using CustomerBasket = ShopHub.Basket.Domain.Entities.Basket;

namespace ShopHub.Basket.Application.Features.Baskets;

public sealed class BasketService(IBasketRepository repository, ICatalogClient catalogClient, IStockClient stock)
{
    private async Task EnsureStockAsync(Guid productId, int quantity, CancellationToken cancellationToken)
    {
        if (quantity > await stock.GetAvailableAsync(productId, cancellationToken))
            throw new BasketBusinessRuleException("Insufficient stock. Review the quantities in your basket.");
    }

    public async Task<CheckoutBasketResponse> GetCheckoutAsync(string userId, CancellationToken cancellationToken)
    {
        var basket = await repository.GetAsync(userId, cancellationToken);
        if (basket is null) return new CheckoutBasketResponse([], null);

        // Inventory still makes the authoritative reservation during the saga.
        await Parallel.ForEachAsync(basket.Items,
            new ParallelOptions { MaxDegreeOfParallelism = 6, CancellationToken = cancellationToken },
            async (line, token) => await EnsureStockAsync(line.ProductId, line.Quantity, token));
        return new CheckoutBasketResponse(
            basket.Items.Select(item => new CheckoutBasketItemResponse(item.ProductId, item.Quantity, item.Id)).ToArray(),
            Convert.ToHexString(basket.RowVersion));
    }

    public async Task AddItemAsync(string userId, Guid productId, int quantity, CancellationToken cancellationToken)
    {
        CustomerBasket.ValidateItem(productId, quantity);
        if (await catalogClient.GetProductAsync(productId, cancellationToken) is null)
        {
            throw new BasketBusinessRuleException("The selected product is not available.");
        }

        var basket = await repository.LoadAsync(userId, cancellationToken);
        var current = basket?.Items.SingleOrDefault(x => x.ProductId == productId)?.Quantity ?? 0;
        await EnsureStockAsync(productId, current + quantity, cancellationToken);
        if (basket is null)
        {
            basket = CustomerBasket.Create(userId);
            repository.Add(basket);
        }

        basket.AddItem(productId, quantity);
        await repository.SaveAsync(basket, cancellationToken);
    }

    public async Task UpdateItemAsync(string userId, Guid productId, int quantity, CancellationToken cancellationToken)
    {
        CustomerBasket.ValidateItem(productId, quantity);
        var basket = await repository.LoadAsync(userId, cancellationToken);
        if (basket is null) throw new BasketItemNotFoundException(productId);

        var item = basket.Items.SingleOrDefault(x => x.ProductId == productId)
            ?? throw new BasketItemNotFoundException(productId);
        if (quantity > item.Quantity)
            await EnsureStockAsync(productId, quantity, cancellationToken);
        basket.ChangeQuantity(productId, quantity);
        await repository.SaveAsync(basket, cancellationToken);
    }

    public async Task RemoveItemAsync(string userId, Guid productId, CancellationToken cancellationToken)
    {
        CustomerBasket.ValidateProduct(productId);
        var basket = await repository.LoadAsync(userId, cancellationToken);
        if (basket?.RemoveItem(productId) == true)
            await repository.SaveAsync(basket, cancellationToken);
    }

    public async Task ClearAsync(string userId, CancellationToken cancellationToken)
    {
        var basket = await repository.LoadAsync(userId, cancellationToken);
        if (basket?.Clear() == true)
            await repository.SaveAsync(basket, cancellationToken);
    }
}

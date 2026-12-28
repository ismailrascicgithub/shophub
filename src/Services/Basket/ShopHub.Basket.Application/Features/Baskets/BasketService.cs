using ShopHub.Basket.Application.Catalog;
using ShopHub.Basket.Domain;
using CustomerBasket = ShopHub.Basket.Domain.Entities.Basket;

namespace ShopHub.Basket.Application.Features.Baskets;

public sealed class BasketService(IBasketRepository repository, ICatalogClient catalogClient)
{
    public async Task<CheckoutBasketResponse> GetCheckoutAsync(string userId, CancellationToken cancellationToken)
    {
        var basket = await repository.GetAsync(userId, cancellationToken);
        return basket is null
            ? new CheckoutBasketResponse([], null)
            : new CheckoutBasketResponse(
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

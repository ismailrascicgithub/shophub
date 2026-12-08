using ShopHub.Basket.Application.Catalog;
using ShopHub.Basket.Domain.Entities;
using ShopHub.Basket.Validation;

namespace ShopHub.Basket.Features.Baskets;

public sealed class BasketService(IBasketRepository repository, ICatalogClient catalogClient)
{
    public async Task<CheckoutBasketResponse> GetCheckoutAsync(string userId, CancellationToken cancellationToken)
    {
        var basket = await repository.GetAsync(userId, cancellationToken);
        return basket is null
            ? new CheckoutBasketResponse([], null)
            : new CheckoutBasketResponse(
                basket.Items.Select(item => new CheckoutBasketItemResponse(item.ProductId, item.Quantity)).ToArray(),
                Convert.ToHexString(basket.RowVersion));
    }

    public async Task AddItemAsync(string userId, Guid productId, int quantity, CancellationToken cancellationToken)
    {
        Validate(productId, quantity);
        if (await catalogClient.GetProductAsync(productId, cancellationToken) is null)
        {
            throw new BasketBusinessRuleException("The selected product is not available.");
        }

        var basket = await repository.LoadAsync(userId, cancellationToken);
        if (basket is null)
        {
            basket = new Domain.Entities.Basket { UserId = userId };
            repository.Add(basket);
        }

        var item = basket.Items.SingleOrDefault(item => item.ProductId == productId);
        if (item is null)
        {
            if (basket.Items.Count >= BasketValidator.MaxDistinctItems)
            {
                throw new BasketBusinessRuleException("The basket cannot contain more than 50 different products.");
            }

            repository.AddItem(new BasketItem
            {
                BasketId = basket.Id,
                Basket = basket,
                ProductId = productId,
                Quantity = quantity
            });
        }
        else
        {
            if (item.Quantity + quantity > BasketValidator.MaxQuantity)
            {
                throw new BasketValidationException(new() { ["quantity"] = ["Total product quantity cannot exceed 99."] });
            }

            item.Quantity += quantity;
        }

        await SaveMutationAsync(basket, cancellationToken);
    }

    public async Task UpdateItemAsync(string userId, Guid productId, int quantity, CancellationToken cancellationToken)
    {
        Validate(productId, quantity);
        var basket = await repository.LoadAsync(userId, cancellationToken);
        var item = basket?.Items.SingleOrDefault(item => item.ProductId == productId);
        if (basket is null || item is null)
        {
            throw new BasketItemNotFoundException(productId);
        }

        item.Quantity = quantity;
        await SaveMutationAsync(basket, cancellationToken);
    }

    public async Task RemoveItemAsync(string userId, Guid productId, CancellationToken cancellationToken)
    {
        if (productId == Guid.Empty)
        {
            throw new BasketValidationException(new() { ["productId"] = ["Product ID is required."] });
        }

        var basket = await repository.LoadAsync(userId, cancellationToken);
        var item = basket?.Items.SingleOrDefault(item => item.ProductId == productId);
        if (basket is null || item is null)
        {
            return;
        }

        basket.Items.Remove(item);
        repository.RemoveItem(item);
        await SaveMutationAsync(basket, cancellationToken);
    }

    public async Task ClearAsync(string userId, CancellationToken cancellationToken)
    {
        var basket = await repository.LoadAsync(userId, cancellationToken);
        if (basket is null || basket.Items.Count == 0)
        {
            return;
        }

        foreach (var item in basket.Items.ToArray())
        {
            repository.RemoveItem(item);
        }

        basket.Items.Clear();
        await SaveMutationAsync(basket, cancellationToken);
    }

    private static void Validate(Guid productId, int quantity)
    {
        var errors = BasketValidator.Validate(productId, quantity);
        if (errors.Count > 0)
        {
            throw new BasketValidationException(errors);
        }
    }

    private Task SaveMutationAsync(Domain.Entities.Basket basket, CancellationToken cancellationToken)
    {
        basket.Touch();
        return repository.SaveAsync(basket, cancellationToken);
    }
}

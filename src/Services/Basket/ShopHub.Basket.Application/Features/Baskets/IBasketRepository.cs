using ShopHub.Basket.Domain.Entities;

namespace ShopHub.Basket.Features.Baskets;

public interface IBasketRepository
{
    Task<Domain.Entities.Basket?> GetAsync(string userId, CancellationToken cancellationToken);
    Task<Domain.Entities.Basket?> LoadAsync(string userId, CancellationToken cancellationToken);
    void Add(Domain.Entities.Basket basket);
    void AddItem(BasketItem item);
    void RemoveItem(BasketItem item);
    Task SaveAsync(Domain.Entities.Basket basket, CancellationToken cancellationToken);
}

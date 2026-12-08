namespace ShopHub.Order.Application.Clients;

public interface IBasketClient
{
    Task<BasketResponse> GetBasketAsync(string authorization, CancellationToken cancellationToken);
}

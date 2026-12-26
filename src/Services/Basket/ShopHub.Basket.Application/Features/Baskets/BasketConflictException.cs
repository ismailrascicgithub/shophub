namespace ShopHub.Basket.Application.Features.Baskets;

public sealed class BasketConflictException(string message, Exception innerException)
    : Exception(message, innerException);

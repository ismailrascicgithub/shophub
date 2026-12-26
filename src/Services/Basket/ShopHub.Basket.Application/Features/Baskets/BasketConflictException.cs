namespace ShopHub.Basket.Features.Baskets;

public sealed class BasketConflictException(string message, Exception innerException)
    : Exception(message, innerException);

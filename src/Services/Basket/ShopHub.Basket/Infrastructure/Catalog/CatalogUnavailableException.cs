namespace ShopHub.Basket.Infrastructure.Catalog;

public sealed class CatalogUnavailableException(
    string message,
    Exception? innerException = null)
    : Exception(message, innerException);
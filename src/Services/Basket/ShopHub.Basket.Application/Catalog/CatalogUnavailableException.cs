namespace ShopHub.Basket.Application.Catalog;

public sealed class CatalogUnavailableException(
    string message,
    Exception? innerException = null)
    : Exception(message, innerException);
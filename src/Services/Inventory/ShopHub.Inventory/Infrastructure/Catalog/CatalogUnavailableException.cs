namespace ShopHub.Inventory.Infrastructure.Catalog;

public sealed class CatalogUnavailableException(
    Exception? innerException = null)
    : Exception(
        "Catalog Service is temporarily unavailable.",
        innerException);
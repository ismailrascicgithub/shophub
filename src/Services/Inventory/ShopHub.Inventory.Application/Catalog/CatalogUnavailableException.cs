namespace ShopHub.Inventory.Application.Catalog;

public sealed class CatalogUnavailableException(
    Exception? innerException = null)
    : Exception(
        "Catalog Service is temporarily unavailable.",
        innerException);
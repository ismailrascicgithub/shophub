namespace ShopHub.Inventory.Application.Features.Reservations;

public sealed class InventoryConcurrencyException(
    Exception innerException)
    : Exception(
        "Inventory operation exceeded the concurrency retry limit.",
        innerException);
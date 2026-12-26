namespace ShopHub.Inventory.Application.Features.Reservations;

public sealed record ReservationLine(
    Guid ProductId,
    int Quantity);

public sealed record ReserveStockRequest(
    Guid OrderId,
    IReadOnlyList<ReservationLine> Items);

public sealed record StockReservationResult(
    Guid OrderId,
    bool Succeeded,
    string? FailureReason)
{
    public static StockReservationResult Success(
        Guid orderId)
    {
        return new StockReservationResult(
            orderId,
            true,
            null);
    }

    public static StockReservationResult Rejected(
        Guid orderId,
        string reason)
    {
        return new StockReservationResult(
            orderId,
            false,
            reason);
    }
}
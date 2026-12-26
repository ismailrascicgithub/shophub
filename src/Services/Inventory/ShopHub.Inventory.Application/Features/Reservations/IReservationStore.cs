using ShopHub.Inventory.Domain.Entities;

namespace ShopHub.Inventory.Application.Features.Reservations;

public interface IReservationStore
{
    Task<List<StockReservation>> LoadReservationsAsync(Guid orderId, CancellationToken cancellationToken);
    Task<Dictionary<Guid, StockItem>> LoadStockAsync(Guid[] productIds, CancellationToken cancellationToken);
    void AddReservation(StockReservation reservation);
    Task SaveReservationsAsync(CancellationToken cancellationToken);
    Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> operation, Guid orderId, CancellationToken cancellationToken);
}

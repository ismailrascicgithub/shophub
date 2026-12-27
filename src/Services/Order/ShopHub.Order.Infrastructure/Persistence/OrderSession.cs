using Wolverine.EntityFrameworkCore;

namespace ShopHub.Order.Infrastructure.Persistence;

// One scoped outbox owns the tracked entities and pending messages for a checkout operation.
public sealed class OrderSession(IDbContextOutbox<OrderDbContext> outbox)
{
    internal IDbContextOutbox<OrderDbContext> Outbox { get; } = outbox;
}

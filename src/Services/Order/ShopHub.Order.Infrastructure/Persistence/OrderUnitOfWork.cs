using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ShopHub.Order.Application;

namespace ShopHub.Order.Infrastructure.Persistence;

public sealed class OrderUnitOfWork(OrderSession session) : IUnitOfWork
{
    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await session.Outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new OrderConcurrencyException(exception);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new OrderWriteConflictException(exception);
        }
    }
}

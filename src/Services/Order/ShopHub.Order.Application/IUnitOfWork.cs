namespace ShopHub.Order.Application;

public interface IUnitOfWork
{
    Task SaveAsync(CancellationToken cancellationToken);
}

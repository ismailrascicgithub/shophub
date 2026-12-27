namespace ShopHub.Catalog.Application.Contracts;

public interface ICatalogUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

namespace ShopHub.Catalog.Contracts;

public interface ICatalogUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

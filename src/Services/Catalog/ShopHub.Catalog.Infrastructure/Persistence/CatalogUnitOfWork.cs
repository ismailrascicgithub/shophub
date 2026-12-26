using Microsoft.EntityFrameworkCore;
using ShopHub.Catalog.Contracts;

namespace ShopHub.Catalog.Infrastructure.Persistence;

internal sealed class CatalogUnitOfWork(CatalogDbContext dbContext) : ICatalogUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new CatalogConflictException("Product changed", "Reload the product before editing it again.");
        }
        catch (DbUpdateException exception) when (DatabaseErrors.IsUniqueConstraintViolation(exception))
        {
            throw new CatalogPersistenceConflictException(true, exception);
        }
        catch (DbUpdateException exception) when (DatabaseErrors.IsConstraintViolation(exception))
        {
            throw new CatalogPersistenceConflictException(false, exception);
        }
    }
}

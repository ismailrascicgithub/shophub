using Microsoft.EntityFrameworkCore;
using ShopHub.Basket.Domain.Entities;
using ShopHub.Basket.Features.Baskets;

namespace ShopHub.Basket.Infrastructure.Persistence;

internal sealed class BasketRepository(BasketDbContext dbContext) : IBasketRepository
{
    public Task<Domain.Entities.Basket?> GetAsync(string userId, CancellationToken cancellationToken) =>
        dbContext.Baskets.AsNoTracking().Include(basket => basket.Items)
            .SingleOrDefaultAsync(basket => basket.UserId == userId, cancellationToken);

    public Task<Domain.Entities.Basket?> LoadAsync(string userId, CancellationToken cancellationToken) =>
        dbContext.Baskets.Include(basket => basket.Items)
            .SingleOrDefaultAsync(basket => basket.UserId == userId, cancellationToken);

    public void Add(Domain.Entities.Basket basket) => dbContext.Baskets.Add(basket);
    public void AddItem(BasketItem item) => dbContext.BasketItems.Add(item);
    public void RemoveItem(BasketItem item) => dbContext.BasketItems.Remove(item);

    public async Task SaveAsync(Domain.Entities.Basket basket, CancellationToken cancellationToken)
    {
        var entry = dbContext.Entry(basket);
        if (entry.State != EntityState.Added)
        {
            entry.Property(value => value.UpdatedAt).IsModified = true;
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new BasketConflictException(
                "The basket was modified by another request. Refresh the basket and try again.", exception);
        }
        catch (DbUpdateException exception) when (BasketDatabaseErrors.IsUniqueConstraintViolation(exception))
        {
            throw new BasketConflictException(
                "A concurrent basket modification occurred. Refresh the basket and try again.", exception);
        }
    }
}

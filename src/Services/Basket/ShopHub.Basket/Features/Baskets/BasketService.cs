using Microsoft.EntityFrameworkCore;
using ShopHub.Basket.Domain.Entities;
using ShopHub.Basket.Infrastructure.Persistence;
using ShopHub.Basket.Validation;
using ShopHub.Common.Exceptions;
using ShopHub.Basket.Infrastructure.Catalog;

namespace ShopHub.Basket.Features.Baskets;

public sealed class BasketService(
    BasketDbContext dbContext,
    ICatalogClient catalogClient,
    ILogger<BasketService> logger)
{
    public async Task<Domain.Entities.Basket?> GetAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        return await dbContext.Baskets
            .AsNoTracking()
            .Include(x => x.Items)
            .SingleOrDefaultAsync(
                x => x.UserId == userId,
                cancellationToken);
    }

    public async Task AddItemAsync(
        string userId,
        Guid productId,
        int quantity,
        CancellationToken cancellationToken)
    {
        Validate(productId, quantity);

        await EnsureProductAvailableAsync(
        productId,
        cancellationToken);

        await ExecuteMutationAsync(async () =>
        {
            var basket = await LoadBasketAsync(
                userId,
                cancellationToken);

            if (basket is null)
            {
                basket = new Domain.Entities.Basket
                {
                    UserId = userId
                };

                dbContext.Baskets.Add(basket);
            }

            var item = basket.Items.SingleOrDefault(
                x => x.ProductId == productId);

            if (item is null)
            {
                if (basket.Items.Count >=
                    BasketValidator.MaxDistinctItems)
                {
                    throw new BusinessRuleException(
                        "The basket cannot contain more than 50 different products.");
                }

                var newItem = new BasketItem
                {
                    BasketId = basket.Id,
                    Basket = basket,
                    ProductId = productId,
                    Quantity = quantity
                };

                dbContext.BasketItems.Add(newItem);
            }
            else
            {
                var newQuantity = item.Quantity + quantity;

                if (newQuantity >
                    BasketValidator.MaxQuantity)
                {
                    throw new RequestValidationException(
                        "quantity",
                        "Total product quantity cannot exceed 99.");
                }

                item.Quantity = newQuantity;
            }

            TouchBasket(basket);

            await dbContext.SaveChangesAsync(
                cancellationToken);
        });

        logger.LogInformation(
            "Basket item added. ProductId: {ProductId}, Quantity: {Quantity}",
            productId,
            quantity);
    }

    public async Task UpdateItemAsync(
        string userId,
        Guid productId,
        int quantity,
        CancellationToken cancellationToken)
    {
        Validate(productId, quantity);

        await ExecuteMutationAsync(async () =>
        {
            var basket = await LoadBasketAsync(
                userId,
                cancellationToken);

            var item = basket?.Items.SingleOrDefault(
                x => x.ProductId == productId);

            if (basket is null || item is null)
            {
                throw new NotFoundException(
                    "Basket item",
                    productId);
            }

            item.Quantity = quantity;

            TouchBasket(basket);

            await dbContext.SaveChangesAsync(
                cancellationToken);
        });

        logger.LogInformation(
            "Basket item updated. ProductId: {ProductId}, Quantity: {Quantity}",
            productId,
            quantity);
    }

    public async Task RemoveItemAsync(
        string userId,
        Guid productId,
        CancellationToken cancellationToken)
    {
        if (productId == Guid.Empty)
        {
            throw new RequestValidationException(
                "productId",
                "Product ID is required.");
        }

        await ExecuteMutationAsync(async () =>
        {
            var basket = await LoadBasketAsync(
                userId,
                cancellationToken);

            var item = basket?.Items.SingleOrDefault(
                x => x.ProductId == productId);

            if (basket is null || item is null)
            {
                return;
            }

            basket.Items.Remove(item);

            dbContext.BasketItems.Remove(item);

            TouchBasket(basket);

            await dbContext.SaveChangesAsync(
                cancellationToken);
        });

        logger.LogInformation(
            "Basket item removal completed. ProductId: {ProductId}",
            productId);
    }

    public async Task ClearAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        await ExecuteMutationAsync(async () =>
        {
            var basket = await LoadBasketAsync(
                userId,
                cancellationToken);

            if (basket is null ||
                basket.Items.Count == 0)
            {
                return;
            }

            dbContext.BasketItems.RemoveRange(
                basket.Items.ToList());

            basket.Items.Clear();

            TouchBasket(basket);

            await dbContext.SaveChangesAsync(
                cancellationToken);
        });

        logger.LogInformation(
            "Basket clear operation completed");
    }

    private Task<Domain.Entities.Basket?> LoadBasketAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        return dbContext.Baskets
            .Include(x => x.Items)
            .SingleOrDefaultAsync(
                x => x.UserId == userId,
                cancellationToken);
    }

    private static void Validate(
        Guid productId,
        int quantity)
    {
        var errors = BasketValidator.Validate(
            productId,
            quantity);

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }
    }

    private void TouchBasket(
        Domain.Entities.Basket basket)
    {
        basket.Touch();

        var entry = dbContext.Entry(basket);

        if (entry.State != EntityState.Added)
        {
            entry.Property(x => x.UpdatedAt)
                .IsModified = true;
        }
    }

    private async Task ExecuteMutationAsync(
        Func<Task> operation)
    {
        try
        {
            await operation();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "The basket was modified by another request. Refresh the basket and try again.");
        }
        catch (DbUpdateException exception)
            when (BasketDatabaseErrors
                .IsUniqueConstraintViolation(exception))
        {
            throw new ConflictException(
                "A concurrent basket modification occurred. Refresh the basket and try again.");
        }
    }

    private async Task EnsureProductAvailableAsync(
    Guid productId,
    CancellationToken cancellationToken)
    {
        var product = await catalogClient.GetProductAsync(
            productId,
            cancellationToken);

        if (product is null)
        {
            throw new BusinessRuleException(
                "The selected product is not available.");
        }
    }
}
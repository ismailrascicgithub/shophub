using Microsoft.AspNetCore.Builder;
using ShopHub.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ShopHub.Catalog.Infrastructure.Persistence.Seed;

public static class CatalogDatabaseInitializer
{
    public static async Task InitializeCatalogDatabaseAsync(
        this WebApplication app,
        CancellationToken cancellationToken = default)
    {
        var applyMigrations = app.Configuration.GetValue<bool>(
            "Database:ApplyMigrations");

        var seedDemoData = app.Configuration.GetValue<bool>(
            "Database:SeedDemoData");

        if (!applyMigrations && !seedDemoData)
        {
            return;
        }

        await using var scope =
            app.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<CatalogDbContext>();

        var logger = scope.ServiceProvider
            .GetRequiredService<ILogger<CatalogDbContext>>();

        if (applyMigrations)
        {
            logger.LogInformation(
                "Applying Catalog database migrations");

            await dbContext.Database.MigrateAsync(
                cancellationToken);
        }

        if (!seedDemoData)
        {
            return;
        }

        logger.LogInformation(
            "Checking Catalog demonstration data");

        var strategy =
            dbContext.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            dbContext.ChangeTracker.Clear();

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync(
                    cancellationToken);

            var categories =
                new Dictionary<string, Category>(
                    StringComparer.OrdinalIgnoreCase);

            foreach (var seedCategory in
                     CatalogSeedData.CreateCategories())
            {
                var existing = await dbContext.Categories
                    .SingleOrDefaultAsync(
                        x => x.Id == seedCategory.Id,
                        cancellationToken);

                existing ??= await dbContext.Categories
                    .SingleOrDefaultAsync(
                        x => x.Name == seedCategory.Name,
                        cancellationToken);

                if (existing is not null)
                {
                    categories[seedCategory.Name] =
                        existing;

                    continue;
                }

                dbContext.Categories.Add(seedCategory);

                categories[seedCategory.Name] =
                    seedCategory;
            }

            await dbContext.SaveChangesAsync(
                cancellationToken);

            var products =
                CatalogSeedData.CreateProducts(categories);

            var addedProducts = 0;

            foreach (var product in products)
            {
                var exists = await dbContext.Products
                    .AnyAsync(
                        x => x.Id == product.Id ||
                             x.Sku == product.Sku,
                        cancellationToken);

                if (exists)
                {
                    continue;
                }

                dbContext.Products.Add(product);
                addedProducts++;
            }

            await dbContext.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            logger.LogInformation(
                "Catalog seed completed. Added {ProductCount} products",
                addedProducts);
        });
    }
}

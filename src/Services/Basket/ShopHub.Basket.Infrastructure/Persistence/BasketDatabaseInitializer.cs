using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ShopHub.Basket.Infrastructure.Persistence;

public static class BasketDatabaseInitializer
{
    public static async Task InitializeBasketDatabaseAsync(
        this WebApplication app,
        CancellationToken cancellationToken = default)
    {
        var applyMigrations =
            app.Configuration.GetValue<bool>(
                "Database:ApplyMigrations");

        if (!applyMigrations)
        {
            return;
        }

        await using var scope =
            app.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<BasketDbContext>();

        var logger = scope.ServiceProvider
            .GetRequiredService<ILogger<BasketDbContext>>();

        logger.LogInformation(
            "Applying Basket database migrations");

        await dbContext.Database.MigrateAsync(
            cancellationToken);

        logger.LogInformation(
            "Basket database migrations completed");
    }
}

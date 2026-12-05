using Microsoft.EntityFrameworkCore;

namespace ShopHub.Inventory.Infrastructure.Persistence;

public static class InventoryDatabaseInitializer
{
    public static async Task InitializeInventoryDatabaseAsync(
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
            .GetRequiredService<InventoryDbContext>();

        app.Logger.LogInformation(
            "Applying Inventory database migrations");

        await dbContext.Database.MigrateAsync(
            cancellationToken);

        app.Logger.LogInformation(
            "Inventory database migrations completed");
    }
}
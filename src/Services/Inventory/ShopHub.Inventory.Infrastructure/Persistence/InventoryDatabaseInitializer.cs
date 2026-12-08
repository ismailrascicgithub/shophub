using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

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

        var seedDemoData =
            app.Configuration.GetValue<bool>(
                "Database:SeedDemoData");

        if (!applyMigrations && !seedDemoData)
        {
            return;
        }

        await using var scope =
            app.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<InventoryDbContext>();

        if (applyMigrations)
        {
            app.Logger.LogInformation(
                "Applying Inventory database migrations");

            await dbContext.Database.MigrateAsync(
                cancellationToken);

            app.Logger.LogInformation(
                "Inventory database migrations completed");
        }

        if (seedDemoData)
        {
            await InventoryDataSeeder.SeedAsync(
                dbContext,
                app.Logger,
                cancellationToken);
        }
    }
}

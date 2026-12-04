using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ShopHub.Persistence.Extensions;

public static class DatabaseMigrationExtensions
{
    public static async Task ApplyDatabaseMigrationsAsync<TContext>(
        this WebApplication app)
        where TContext : DbContext
    {
        await using var scope =
            app.Services.CreateAsyncScope();

        var context =
            scope.ServiceProvider
                .GetRequiredService<TContext>();

        app.Logger.LogInformation(
            "Applying database migrations for {DbContext}",
            typeof(TContext).Name);

        await context.Database.MigrateAsync();

        app.Logger.LogInformation(
            "Database migrations completed for {DbContext}",
            typeof(TContext).Name);
    }
}
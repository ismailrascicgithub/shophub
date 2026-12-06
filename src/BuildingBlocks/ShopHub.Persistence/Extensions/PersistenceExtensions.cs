using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ShopHub.Persistence.Extensions;

public static class PersistenceExtensions
{
    public static WebApplicationBuilder AddSqlServerPersistence<TContext>(
    this WebApplicationBuilder builder,
    bool enableRetryOnFailure = true)
    where TContext : DbContext
    {
        var connectionString =
            builder.Configuration.GetConnectionString("Database");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'Database' is not configured.");
        }

        builder.Services.AddDbContext<TContext>(options =>
        {
            options.UseSqlServer(
                connectionString,
                sqlOptions =>
                {
                    if (enableRetryOnFailure)
                    {
                        sqlOptions.EnableRetryOnFailure(
                            maxRetryCount: 3,
                            maxRetryDelay: TimeSpan.FromSeconds(5),
                            errorNumbersToAdd: null);
                    }

                    sqlOptions.CommandTimeout(30);
                });
        });

        builder.Services
            .AddHealthChecks()
            .AddDbContextCheck<TContext>(
                name: "database",
                failureStatus: HealthStatus.Unhealthy,
                tags: ["ready"]);

        return builder;
    }
}
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ShopHub.Inventory.Infrastructure.Persistence;

namespace ShopHub.Inventory.IntegrationTests;

public sealed class InventoryDatabaseFixture
{
    private readonly DbContextOptions<InventoryDbContext>
        _options;

    public InventoryDatabaseFixture()
    {
        var connectionString =
            Environment.GetEnvironmentVariable(
                "SHOPHUB_INVENTORY_TEST_CONNECTION");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "SHOPHUB_INVENTORY_TEST_CONNECTION is required.");
        }

        var builder = new SqlConnectionStringBuilder(
            connectionString);

        if (!string.Equals(
                builder.InitialCatalog,
                "InventoryTestDb",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Integration tests must use InventoryTestDb.");
        }

        _options =
            new DbContextOptionsBuilder<InventoryDbContext>()
                .UseSqlServer(
                    connectionString,
                    options =>
                    {
                        options.EnableRetryOnFailure(
                            maxRetryCount: 3,
                            maxRetryDelay:
                                TimeSpan.FromSeconds(5),
                            errorNumbersToAdd: null);
                    })
                .Options;

        using var context = CreateContext();

        context.Database.Migrate();
    }

    public InventoryDbContext CreateContext()
    {
        return new InventoryDbContext(_options);
    }
}
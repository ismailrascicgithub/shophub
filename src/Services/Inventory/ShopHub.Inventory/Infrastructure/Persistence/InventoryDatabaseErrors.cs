using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ShopHub.Inventory.Infrastructure.Persistence;

internal static class InventoryDatabaseErrors
{
    public static bool IsUniqueConstraintViolation(
        DbUpdateException exception)
    {
        return exception.InnerException is SqlException
        {
            Number: 2601 or 2627
        };
    }
}
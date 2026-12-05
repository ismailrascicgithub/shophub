using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ShopHub.Basket.Infrastructure.Persistence;

internal static class BasketDatabaseErrors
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
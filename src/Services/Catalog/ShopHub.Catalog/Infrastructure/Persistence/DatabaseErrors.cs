using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ShopHub.Catalog.Infrastructure.Persistence;


internal static class DatabaseErrors
{
    public static bool IsUniqueConstraintViolation(
        DbUpdateException exception)
    {
        return exception.InnerException is SqlException
        {
            Number: 2601 or 2627
        };
    }

    public static bool IsConstraintViolation(
        DbUpdateException exception)
    {
        return exception.InnerException is SqlException
        {
            Number: 547
        };
    }
}
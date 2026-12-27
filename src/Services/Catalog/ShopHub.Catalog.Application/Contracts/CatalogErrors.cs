namespace ShopHub.Catalog.Application.Contracts;

public sealed class CatalogValidationException(Dictionary<string, string[]> errors) : Exception
{
    public Dictionary<string, string[]> Errors { get; } = errors;

    public static void ThrowIfInvalid(Dictionary<string, string[]> errors)
    {
        if (errors.Count != 0)
        {
            throw new CatalogValidationException(errors);
        }
    }
}

public sealed class CatalogNotFoundException(string title) : Exception(title);

public sealed class CatalogConflictException(string title, string? detail = null) : Exception(title)
{
    public string? Detail { get; } = detail;
}

public sealed class CatalogPersistenceConflictException(bool isUniqueViolation, Exception innerException)
    : Exception("The catalog change violates a persistence constraint.", innerException)
{
    public bool IsUniqueViolation { get; } = isUniqueViolation;
}

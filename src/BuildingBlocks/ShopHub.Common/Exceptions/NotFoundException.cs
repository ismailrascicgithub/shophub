namespace ShopHub.Common.Exceptions;

public sealed class NotFoundException : Exception
{
    public NotFoundException(string message)
        : base(message)
    {
    }

    public NotFoundException(string entityName, object id)
        : base($"{entityName} with identifier '{id}' was not found.")
    {
    }
}
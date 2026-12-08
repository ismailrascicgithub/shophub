namespace ShopHub.Order.Application;

public sealed class OrderDependencyException(string message) : Exception(message);

public sealed class OrderNotFoundException(string resource, Guid id)
    : Exception($"Resource '{resource}' with identifier '{id}' was not found.")
{
    public string Resource { get; } = resource;
    public Guid Id { get; } = id;
}

public sealed class OrderValidationException(Dictionary<string, string[]> errors)
    : Exception("Request validation failed.")
{
    public Dictionary<string, string[]> Errors { get; } = errors;

    public OrderValidationException(string field, string message)
        : this(new Dictionary<string, string[]> { [field] = [message] })
    {
    }
}

public sealed class OrderWriteConflictException(Exception inner) : Exception(inner.Message, inner);

public sealed class OrderConcurrencyException(Exception inner) : Exception(inner.Message, inner);

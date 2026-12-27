namespace ShopHub.Basket.Domain;

public sealed class BasketValidationException(Dictionary<string, string[]> errors) : Exception
{
    public Dictionary<string, string[]> Errors { get; } = errors;
}

public sealed class BasketItemNotFoundException(Guid productId) : Exception
{
    public Guid ProductId { get; } = productId;
}

public sealed class BasketBusinessRuleException(string message) : Exception(message);


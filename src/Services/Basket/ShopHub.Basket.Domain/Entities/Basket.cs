namespace ShopHub.Basket.Domain.Entities;

public sealed class Basket
{
    private readonly List<BasketItem> _items = [];
    private Basket() { }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string UserId { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];
    public IReadOnlyCollection<BasketItem> Items => _items.AsReadOnly();

    public static Basket Create(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId) || userId.Length > 255)
            throw new BasketBusinessRuleException("A valid basket owner is required.");

        var basket = new Basket { UserId = userId };
        basket.UpdatedAt = basket.CreatedAt;
        return basket;
    }

    public static void ValidateItem(Guid productId, int quantity)
    {
        ValidateProduct(productId);
        if (quantity is < 1 or > 99)
            throw new BasketValidationException(new() { ["quantity"] = ["Quantity must be between 1 and 99."] });
    }

    public static void ValidateProduct(Guid productId)
    {
        if (productId == Guid.Empty)
            throw new BasketValidationException(new() { ["productId"] = ["Product ID is required."] });
    }

    public void AddItem(Guid productId, int quantity)
    {
        ValidateItem(productId, quantity);
        var item = Find(productId);
        if (item is null)
        {
            if (_items.Count >= 50)
                throw new BasketBusinessRuleException("The basket cannot contain more than 50 different products.");

            _items.Add(new BasketItem(this, productId, quantity));
        }
        else
        {
            item.ChangeQuantity(item.Quantity + quantity);
        }
        Touch();
    }

    public void ChangeQuantity(Guid productId, int quantity)
    {
        ValidateItem(productId, quantity);
        var item = Find(productId) ?? throw new BasketItemNotFoundException(productId);
        item.ChangeQuantity(quantity);
        Touch();
    }

    public bool RemoveItem(Guid productId)
    {
        ValidateProduct(productId);
        var item = Find(productId);
        if (item is null) return false;
        _items.Remove(item);
        Touch();
        return true;
    }

    public bool Clear()
    {
        if (_items.Count == 0) return false;
        _items.Clear();
        Touch();
        return true;
    }

    public IReadOnlyList<BasketItemChange> RemovePurchasedItems(
        IEnumerable<(Guid? BasketItemId, Guid ProductId, int Quantity)> purchased)
    {
        var lines = purchased.ToArray();
        foreach (var line in lines)
            ValidateItem(line.ProductId, line.Quantity);

        var changes = new List<BasketItemChange>();
        foreach (var line in lines)
        {
            // Legacy confirmations without a line ID cannot safely identify a purchase.
            var item = _items.SingleOrDefault(x => x.Id == line.BasketItemId && x.ProductId == line.ProductId);
            if (item is null) continue;
            var remaining = Math.Max(0, item.Quantity - line.Quantity);
            changes.Add(new BasketItemChange(item.Id, item.ProductId, item.Quantity, remaining));
            if (remaining == 0)
                _items.Remove(item);
            else
                item.ChangeQuantity(remaining);
        }

        if (changes.Count > 0) Touch();
        return changes;
    }

    private BasketItem? Find(Guid productId) => _items.SingleOrDefault(x => x.ProductId == productId);
    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}

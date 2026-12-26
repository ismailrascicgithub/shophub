using ShopHub.Catalog.Domain.ValueObjects;

namespace ShopHub.Catalog.Domain.Entities;

public sealed class Product
{
    private Product() { }

    public Guid Id { get; private set; }
    public Guid CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public Sku StockCode { get; private set; } = null!;
    public Money UnitPrice { get; private set; } = null!;
    public string? ImageUrl { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public string Sku { get => StockCode.Value; private set => StockCode = new Sku(value); }
    public decimal Price { get => UnitPrice.Amount; private set => UnitPrice = new Money(value); }

    public static Product Create(Category category, string name, string? description, Sku sku,
        Money price, string? imageUrl, bool active = true, Guid? id = null)
    {
        if (id == Guid.Empty)
            throw new ProductRuleException("id", "Product ID is required.");

        var product = new Product { Id = id ?? Guid.NewGuid() };
        product.UpdateDetails(category, name, description, sku, price, imageUrl, active);
        product.CreatedAt = product.UpdatedAt;
        return product;
    }

    public void UpdateDetails(Category category, string name, string? description, Sku sku,
        Money price, string? imageUrl, bool active)
    {
        if (category is null || category.Id == Guid.Empty)
            throw new ProductRuleException("categoryId", "Category is required.");
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
            throw new ProductRuleException("name", "Product name must contain between 1 and 200 characters.");
        if (description?.Trim().Length > 4000)
            throw new ProductRuleException("description", "Description cannot exceed 4000 characters.");
        ArgumentNullException.ThrowIfNull(sku);
        var url = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
        if (url is not null && (url.Length > 2048 || !Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https")))
            throw new ProductRuleException("imageUrl", "Image URL must be a valid HTTP or HTTPS URL.");

        ChangePrice(price);
        CategoryId = category.Id;
        Category = category;
        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
        StockCode = sku;
        ImageUrl = url;
        if (active) Activate();
        else Deactivate();
    }

    public void ChangePrice(Money price)
    {
        ArgumentNullException.ThrowIfNull(price);
        if (price.Amount <= 0)
            throw new ProductRuleException("price", "Price must be positive.");

        UnitPrice = price;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public bool Activate() => SetActivity(true);
    public bool Deactivate() => SetActivity(false);

    private bool SetActivity(bool active)
    {
        if (IsActive == active) return false;
        IsActive = active;
        UpdatedAt = DateTimeOffset.UtcNow;
        return true;
    }
}

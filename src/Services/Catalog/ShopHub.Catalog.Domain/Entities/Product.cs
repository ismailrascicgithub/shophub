namespace ShopHub.Catalog.Domain.Entities;

public sealed class Product
{
    public byte[] RowVersion { get; private set; } = [];

    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Sku { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public string? ImageUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; } =
        DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } =
        DateTimeOffset.UtcNow;

    public static string NormalizeSku(string sku) => sku.Trim().ToUpperInvariant();

    public void UpdateDetails(
        Category category,
        string name,
        string? description,
        string sku,
        decimal price,
        string? imageUrl,
        bool isActive)
    {
        CategoryId = category.Id;
        Category = category;
        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
        Sku = NormalizeSku(sku);
        Price = price;
        ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
        IsActive = isActive;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public bool Deactivate()
    {
        if (!IsActive)
        {
            return false;
        }

        IsActive = false;
        UpdatedAt = DateTimeOffset.UtcNow;
        return true;
    }
}

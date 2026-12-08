namespace ShopHub.Catalog.Domain.Entities;

public sealed class Category
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; } =
        DateTimeOffset.UtcNow;

    public ICollection<Product> Products { get; set; } =
        new List<Product>();

    public void UpdateDetails(string name, string? description)
    {
        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
    }
}

using ShopHub.Catalog.Domain.Entities;

namespace ShopHub.Catalog.Infrastructure.Persistence.Seed;

internal static class CatalogSeedData
{
    public static IReadOnlyList<Category> CreateCategories()
    {
        return
        [
            new Category
            {
                Id = Guid.Parse(
                    "10000000-0000-0000-0000-000000000001"),
                Name = "Electronics",
                Description =
                    "Electronic devices and everyday technology."
            },
            new Category
            {
                Id = Guid.Parse(
                    "10000000-0000-0000-0000-000000000002"),
                Name = "Computers",
                Description =
                    "Computers, monitors and peripherals."
            },
            new Category
            {
                Id = Guid.Parse(
                    "10000000-0000-0000-0000-000000000003"),
                Name = "Home & Office",
                Description =
                    "Products for home and office environments."
            },
            new Category
            {
                Id = Guid.Parse(
                    "10000000-0000-0000-0000-000000000004"),
                Name = "Accessories",
                Description =
                    "Practical everyday accessories."
            }
        ];
    }

    public static IReadOnlyList<Product> CreateProducts(
        IReadOnlyDictionary<string, Guid> categories)
    {
        return
        [
            CreateProduct(
                1, categories["Electronics"],
                "Wireless Headphones",
                "Bluetooth headphones with comfortable ear cushions.",
                "ELEC-001", 79.99m),

            CreateProduct(
                2, categories["Electronics"],
                "Portable Bluetooth Speaker",
                "Compact rechargeable wireless speaker.",
                "ELEC-002", 49.99m),

            CreateProduct(
                3, categories["Electronics"],
                "Smart Watch",
                "Smart watch with activity tracking.",
                "ELEC-003", 129.99m),

            CreateProduct(
                4, categories["Electronics"],
                "USB-C Power Bank",
                "Portable 10000 mAh power bank.",
                "ELEC-004", 34.99m),

            CreateProduct(
                5, categories["Computers"],
                "Mechanical Keyboard",
                "Mechanical keyboard with tactile switches.",
                "COMP-001", 89.99m),

            CreateProduct(
                6, categories["Computers"],
                "Wireless Mouse",
                "Ergonomic wireless optical mouse.",
                "COMP-002", 29.99m),

            CreateProduct(
                7, categories["Computers"],
                "27-inch Monitor",
                "27-inch IPS computer monitor.",
                "COMP-003", 249.99m),

            CreateProduct(
                8, categories["Computers"],
                "USB-C Docking Station",
                "Multiport docking station for laptops.",
                "COMP-004", 119.99m),

            CreateProduct(
                9, categories["Home & Office"],
                "LED Desk Lamp",
                "Adjustable LED desk lamp.",
                "HOME-001", 39.99m),

            CreateProduct(
                10, categories["Home & Office"],
                "Laptop Stand",
                "Adjustable aluminium laptop stand.",
                "HOME-002", 34.99m),

            CreateProduct(
                11, categories["Home & Office"],
                "Desk Organizer",
                "Compact organizer for office accessories.",
                "HOME-003", 19.99m),

            CreateProduct(
                12, categories["Home & Office"],
                "Office Chair",
                "Ergonomic office chair.",
                "HOME-004", 199.99m),

            CreateProduct(
                13, categories["Accessories"],
                "Laptop Backpack",
                "Protective backpack for everyday use.",
                "ACC-001", 44.99m),

            CreateProduct(
                14, categories["Accessories"],
                "USB-C Cable",
                "Durable USB-C charging cable.",
                "ACC-002", 12.99m),

            CreateProduct(
                15, categories["Accessories"],
                "Mouse Pad",
                "Large non-slip mouse pad.",
                "ACC-003", 14.99m),

            CreateProduct(
                16, categories["Accessories"],
                "Travel Adapter",
                "Compact universal travel adapter.",
                "ACC-004", 24.99m)
        ];
    }

    private static Product CreateProduct(
        int number,
        Guid categoryId,
        string name,
        string description,
        string sku,
        decimal price)
    {
        return new Product
        {
            Id = Guid.Parse(
                $"20000000-0000-0000-0000-{number:D12}"),
            CategoryId = categoryId,
            Name = name,
            Description = description,
            Sku = sku,
            Price = price,
            ImageUrl = null,
            IsActive = true
        };
    }
}
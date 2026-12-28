using ShopHub.Basket.Domain;
using ShopHub.Catalog.Domain;
using ShopHub.Catalog.Domain.Entities;
using ShopHub.Catalog.Domain.ValueObjects;
using CustomerBasket = ShopHub.Basket.Domain.Entities.Basket;

namespace ShopHub.UnitTests;

public sealed class AggregateTests
{
    [Fact]
    public void BasketMergesLinesAndRejectsOverflowWithoutChangingQuantity()
    {
        var basket = CustomerBasket.Create("buyer");
        var id = Guid.NewGuid();
        basket.AddItem(id, 50);
        basket.AddItem(id, 49);
        Assert.Throws<BasketValidationException>(() => basket.AddItem(id, 1));
        Assert.Equal(99, Assert.Single(basket.Items).Quantity);
        basket.ChangeQuantity(id, 3);
        Assert.Equal(3, Assert.Single(basket.Items).Quantity);
        Assert.True(basket.RemoveItem(id));
        Assert.False(basket.RemoveItem(id));
        Assert.Throws<BasketItemNotFoundException>(() => basket.ChangeQuantity(id, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100)]
    public void InvalidQuantitiesNeverEnterBasket(int quantity)
    {
        var basket = CustomerBasket.Create("buyer");
        var id = Guid.NewGuid();
        Assert.Throws<BasketValidationException>(() => basket.AddItem(id, quantity));
        basket.AddItem(id, 1);
        Assert.Throws<BasketValidationException>(() => basket.ChangeQuantity(id, quantity));
        Assert.Equal(1, Assert.Single(basket.Items).Quantity);
    }

    [Fact]
    public void FullBasketAllowsExistingProductAndCanBeCleared()
    {
        var basket = CustomerBasket.Create("buyer");
        for (var i = 0; i < 50; i++)
            basket.AddItem(Guid.NewGuid(), 1);

        Assert.Throws<BasketBusinessRuleException>(() => basket.AddItem(Guid.NewGuid(), 1));
        basket.AddItem(basket.Items.First().ProductId, 1);
        Assert.Equal(50, basket.Items.Count);
        Assert.True(basket.Clear());
        Assert.False(basket.Clear());
        Assert.Empty(basket.Items);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ConfirmationCannotRemoveReplacementOrTouchBasket(bool legacy)
    {
        var basket = CustomerBasket.Create("buyer");
        var product = Guid.NewGuid();
        basket.AddItem(product, 1);
        var original = Assert.Single(basket.Items);
        basket.Clear();
        basket.AddItem(product, 1);
        var replacement = Assert.Single(basket.Items);
        var updatedAt = basket.UpdatedAt;

        basket.RemovePurchasedItems([(legacy ? null : original.Id, product, 1)]);

        Assert.NotEqual(original.Id, replacement.Id);
        Assert.Same(replacement, Assert.Single(basket.Items));
        Assert.Equal(updatedAt, basket.UpdatedAt);
    }

    [Fact]
    public void ConfirmationPreservesAdditionalUnitsAndUnrelatedProducts()
    {
        var basket = CustomerBasket.Create("buyer");
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var third = Guid.NewGuid();
        basket.AddItem(first, 4);
        basket.AddItem(second, 1);
        basket.AddItem(third, 2);
        basket.RemovePurchasedItems([
            (basket.Items.Single(x => x.ProductId == first).Id, first, 3),
            (basket.Items.Single(x => x.ProductId == second).Id, second, 2),
            (Guid.NewGuid(), Guid.NewGuid(), 1)]);
        Assert.Equal(2, basket.Items.Count);
        Assert.Contains(basket.Items, x => x.ProductId == first && x.Quantity == 1);
        Assert.Contains(basket.Items, x => x.ProductId == third && x.Quantity == 2);
    }

    [Fact]
    public void ValueObjectsCompareByNormalizedValueAndEnforceCatalogRules()
    {
        Assert.Equal(new Sku(" mon-27 "), new Sku("MON-27"));
        Assert.Equal(new Money(12.30m), new Money(12.3m, "BAM"));
        Assert.Throws<ProductRuleException>(() => new Sku(" "));
        Assert.Throws<ProductRuleException>(() => new Sku(new string('a', 51)));
        Assert.Throws<ProductRuleException>(() => new Money(1.001m));
        Assert.Throws<ProductRuleException>(() => new Money(-1m));
        Assert.Throws<ProductRuleException>(() => new Money(1m, "EUR"));
    }

    [Fact]
    public void InvalidEditPreservesPreviousProductState()
    {
        var category = new Category();
        var product = Product.Create(category, "Monitor", null, new Sku("M1"), new Money(99), null);
        var updated = product.UpdatedAt;
        Assert.Throws<ProductRuleException>(() => product.UpdateDetails(category, "Other", null,
            new Sku("M2"), new Money(120), "file:///image", false));
        Assert.Throws<ProductRuleException>(() => product.ChangePrice(new Money(0)));
        Assert.Equal("Monitor", product.Name);
        Assert.Equal(99m, product.Price);
        Assert.Equal(updated, product.UpdatedAt);
        Assert.True(product.IsActive);
        product.ChangePrice(new Money(110));
        Assert.Equal(110m, product.Price);
        Assert.True(product.Deactivate());
        Assert.True(product.Activate());
        Assert.False(product.Activate());
    }
}

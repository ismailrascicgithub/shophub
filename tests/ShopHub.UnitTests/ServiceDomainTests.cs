using ShopHub.Basket.Domain.Entities;
using ShopHub.Catalog.Domain.Entities;
using ShopHub.Catalog.Domain.ValueObjects;
using ShopHub.Identity.Domain.Entities;
using ShopHub.Inventory.Domain;
using ShopHub.Inventory.Domain.Entities;
using ShopHub.Payment.Domain;
using ShopHub.Payment.Domain.Enums;
using OrderPayment = ShopHub.Payment.Domain.Entities.Payment;

namespace ShopHub.UnitTests;

public sealed class ServiceDomainTests
{
    [Fact]
    public void InventoryConfirmAndReleaseAccountForReservedUnits()
    {
        var stock = StockItem.Create(Guid.NewGuid(), 5);
        stock.Reserve(4);

        Assert.Throws<StockRuleException>(() => stock.Reserve(2));
        Assert.Equal(1, stock.AvailableQuantity);
        Assert.Equal(4, stock.ReservedQuantity);

        stock.Confirm(1);
        stock.Release(3);

        Assert.Equal(4, stock.AvailableQuantity);
        Assert.Equal(0, stock.ReservedQuantity);
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("bam")]
    public void PaymentRequiresCanonicalCurrency(string currency)
    {
        Assert.Throws<PaymentRuleException>(() =>
            OrderPayment.Create(Guid.NewGuid(), "customer", 249.99m, currency));
    }

    [Fact]
    public void PaymentCannotBeChangedAfterSuccess()
    {
        var payment = OrderPayment.Create(Guid.NewGuid(), "customer", 249.99m, "BAM");
        payment.MarkSucceeded("SIM-confirmed");

        Assert.Throws<PaymentRuleException>(() => payment.MarkFailed("Declined"));
        Assert.Equal(PaymentStatus.Succeeded, payment.Status);
        Assert.Equal("SIM-confirmed", payment.TransactionReference);
    }

    [Fact]
    public void BasketCheckoutMarkerUsesTheOrderId()
    {
        var id = Guid.NewGuid();
        Assert.Equal(id, ProcessedCheckout.Create(id).OrderId);
    }

    [Fact]
    public void CatalogNormalizesSkuAndDeactivationIsIdempotent()
    {
        var product = Product.Create(new Category(), "Monitor", null, new Sku(" mon-27 "), new Money(100), null);
        Assert.Equal("MON-27", product.StockCode.Value);
        Assert.True(product.Deactivate());
        Assert.False(product.IsActive);
        Assert.False(product.Deactivate());
    }

    [Fact]
    public void IdentityIgnoresStaleClaimsAndAcceptsNewerClaims()
    {
        var profile = UserProfile.Create("customer", "Demo", "Customer", "demo@example.test", 10);

        Assert.False(profile.SynchronizeIdentity("Old", "Name", "old@example.test", 9));
        Assert.Equal("demo@example.test", profile.Email);

        Assert.True(profile.SynchronizeIdentity(" Demo ", " Customer ", "new@example.test", 11));
        Assert.Equal("Demo", profile.FirstName);
        Assert.Equal("new@example.test", profile.Email);
        Assert.Equal(11, profile.LastIdentityTokenIssuedAt);
    }
}

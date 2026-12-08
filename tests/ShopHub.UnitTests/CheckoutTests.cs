using ShopHub.Order.Domain;
using ShopHub.Order.Domain.Entities;
using ShopHub.Order.Domain.Enums;
using ShopHub.Order.Domain.ValueObjects;
using CustomerOrder = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.UnitTests;

public sealed class CheckoutTests
{
    [Fact]
    public void OrderCanBeConfirmedOnlyAfterPaymentSucceeds()
    {
        var order = CreateOrder();
        Assert.Throws<OrderRuleException>(order.EnsureReadyForCheckout);
        order.AddItem(Guid.NewGuid(), "Monitor", 249.99m, 2);
        order.MarkStockReserved();
        order.MarkPaymentProcessing();

        Assert.Throws<OrderRuleException>(order.MarkConfirmed);
        Assert.Equal(OrderStatus.PaymentProcessing, order.Status);

        order.MarkPaymentSucceeded();
        order.MarkConfirmed();

        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.Equal(499.98m, order.TotalAmount);
        Assert.Equal("BAM", order.Currency);
    }

    [Fact]
    public void DeclinedPaymentCanBeCancelledAfterCompensation()
    {
        var order = CreateOrder();
        order.AddItem(Guid.NewGuid(), "Monitor", 249.99m, 1);
        order.MarkStockReserved();
        order.MarkPaymentProcessing();
        order.MarkPaymentFailed("Declined");

        Assert.Throws<OrderRuleException>(order.MarkCancelled);
        order.MarkCompensating();
        order.MarkCancelled();

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal("Declined", order.FailureReason);
    }

    [Fact]
    public void ReviewRequiresRetryLimitAndCooldownAndResetsOnNextPhase()
    {
        var saga = CheckoutSaga.Start(Guid.NewGuid(), "checkout-test");
        var now = saga.CreatedAt.AddMinutes(1);
        saga.RecordCheckoutRetry(now, automatic: true);
        Assert.False(saga.NeedsRecoveryReview(2, now));

        saga.RecordCheckoutRetry(now, automatic: true);
        Assert.False(saga.NeedsRecoveryReview(2, now.AddTicks(-1)));
        Assert.True(saga.NeedsRecoveryReview(2, now));

        var manualRetry = now.AddSeconds(10);
        saga.RecordCheckoutRetry(manualRetry, automatic: false);
        Assert.Equal(2, saga.AutomaticRecoveryAttempts);
        Assert.False(saga.NeedsRecoveryReview(2, now));

        saga.MoveTo(CheckoutSagaState.AwaitingStock, CheckoutSagaState.AwaitingPayment);
        Assert.Equal(0, saga.AutomaticRecoveryAttempts);
        Assert.Null(saga.LastRecoveryAttemptAt);
        Assert.False(saga.NeedsRecoveryReview(2, manualRetry));
    }

    private static CustomerOrder CreateOrder() =>
        CustomerOrder.Create("customer", Guid.NewGuid(),
            new ShippingAddress("Demo Customer", "Main Street", "Sarajevo", "71000", "BA", "+38761123456"),
            PaymentOutcome.Success, "0000000000000001");
}

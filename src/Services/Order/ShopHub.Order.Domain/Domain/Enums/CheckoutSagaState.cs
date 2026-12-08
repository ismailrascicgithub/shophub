namespace ShopHub.Order.Domain.Enums;

public enum CheckoutSagaState
{
    AwaitingStock = 0,
    AwaitingPayment = 1,
    AwaitingStockCommit = 2,
    AwaitingStockRelease = 3,
    Completed = 4,
    Cancelled = 5
}
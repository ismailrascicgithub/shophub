namespace ShopHub.Order.Domain.Enums;

public enum OrderStatus
{
    Pending = 0,
    StockReserved = 1,
    PaymentProcessing = 2,
    PaymentSucceeded = 3,
    Confirmed = 4,
    StockRejected = 5,
    PaymentFailed = 6,
    Compensating = 7,
    Cancelled = 8
}
using ShopHub.Order.Application;
using ShopHub.Order.Domain.Entities;
using ShopHub.Order.Domain.Enums;
using ShopHub.Order.Domain.ValueObjects;
using CustomerOrder = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.UnitTests;

internal sealed class CheckoutStore : IOrderRepository, ICheckoutSagaRepository, IIntegrationEventPublisher, IUnitOfWork
{
    public CustomerOrder Order { get; } = CustomerOrder.Create("customer", Guid.NewGuid(),
        new ShippingAddress("Demo Customer", "Main Street", "Sarajevo", "71000", "BA", "+38761123456"),
        "0000000000000001");
    public CheckoutSaga Saga { get; private set; }
    public bool HasSaga { get; set; } = true;
    public CustomerOrder? Created { get; private set; }
    public Exception? SaveFailure { get; init; }
    public Guid? ActiveOrderId { get; init; }
    public List<object> Saved { get; } = [];
    private readonly List<object> pending = [];

    public CheckoutStore()
    {
        Order.AddItem(Guid.NewGuid(), "Monitor", 249.99m, 1, Guid.NewGuid());
        Saga = CheckoutSaga.Start(Order.Id, "original");
    }

    public Task<CustomerOrder?> LoadOrderAsync(Guid orderId, CancellationToken cancellationToken) =>
        Task.FromResult(orderId == Order.Id ? Order : null);

    public Task<CheckoutSaga?> LoadSagaAsync(Guid orderId, CancellationToken cancellationToken,
        DateTimeOffset? cutoff = null) => Task.FromResult(HasSaga && orderId == Saga.OrderId &&
            (cutoff is null || (Saga.LastRecoveryAttemptAt ?? Saga.UpdatedAt) <= cutoff) ? Saga : null);

    public ValueTask PublishAsync<T>(T message) where T : notnull
    {
        pending.Add(message);
        return ValueTask.CompletedTask;
    }

    public Task SaveAsync(CancellationToken cancellationToken)
    {
        if (SaveFailure is not null)
            throw SaveFailure;
        Saved.AddRange(pending);
        pending.Clear();
        return Task.CompletedTask;
    }

    public PaymentOutcome Outcome { get; set; }

    public void AddOrder(CustomerOrder order, PaymentOutcome outcome)
    {
        Created = order;
        Outcome = outcome;
    }

    public Task<PaymentOutcome> GetPaymentOutcomeAsync(Guid orderId, CancellationToken cancellationToken) =>
        Task.FromResult(Outcome);

    public void AddSaga(CheckoutSaga saga)
    {
        Assert.False(HasSaga);
        Saga = saga;
        HasSaga = true;
    }

    public Task<CustomerOrder> GetOrderSnapshotAsync(Guid orderId, CancellationToken cancellationToken) =>
        Task.FromResult(Order);
    public Task<CustomerOrder?> FindByCheckoutIdAsync(string userId, Guid checkoutId,
        CancellationToken cancellationToken) => Task.FromResult(SaveFailure is null && Created?.CheckoutId == checkoutId && Created.UserId == userId
            ? Created : null);
    public Task<Guid?> FindActiveBasketOrderAsync(string userId, string basketVersion,
        CancellationToken cancellationToken) => Task.FromResult(ActiveOrderId);
}

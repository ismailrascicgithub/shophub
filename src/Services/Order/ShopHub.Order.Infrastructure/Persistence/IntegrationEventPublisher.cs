using ShopHub.Order.Application;

namespace ShopHub.Order.Infrastructure.Persistence;

public sealed class IntegrationEventPublisher(OrderSession session) : IIntegrationEventPublisher
{
    public async ValueTask PublishAsync<T>(T message) where T : notnull =>
        await session.Outbox.PublishAsync(message);
}

namespace ShopHub.Order.Application;

public interface IIntegrationEventPublisher
{
    ValueTask PublishAsync<T>(T message) where T : notnull;
}

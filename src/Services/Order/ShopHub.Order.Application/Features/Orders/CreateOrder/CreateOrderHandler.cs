using ShopHub.Order.Application.Features.Orders.Shared;
using Microsoft.Extensions.Logging;
using ShopHub.Order.Application;
using ShopHub.Order.Domain;

using ShopHub.Contracts.Checkout.V1;
using ShopHub.Order.Domain.Enums;
using ShopHub.Order.Domain.ValueObjects;
using ShopHub.Order.Application.Clients;
using OrderEntity = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.Order.Application.Features.Orders.CreateOrder;

public sealed class CreateOrderHandler(
    IOrderRepository orders,
    IIntegrationEventPublisher publisher,
    IUnitOfWork unitOfWork,
    IBasketClient basketClient,
    ICatalogClient catalogClient,
    ILogger<CreateOrderHandler> logger)
{
    public async Task<OrderResponse> HandleAsync(
        string userId,
        string authorization,
        CreateOrderRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        CreateOrderValidator.Validate(request);

        var existingOrder = await orders.FindByCheckoutIdAsync(
            userId,
            request.CheckoutId,
            cancellationToken);

        if (existingOrder is not null)
        {
            await EnsureSameRequestAsync(existingOrder, request, cancellationToken);

            return OrderResponse.FromEntity(existingOrder);
        }

        var basket = await basketClient.GetBasketAsync(
            authorization,
            cancellationToken);

        if (basket.Items.Count == 0)
        {
            throw new OrderRuleException(
                "Cannot create an order from an empty basket.");
        }

        if (basket.Version is not { Length: 16 } basketVersion)
        {
            throw new OrderDependencyException(
                "The Basket Service did not provide a valid basket version.");
        }

        if (basket.Items.Count > 100)
        {
            throw new OrderRuleException(
                "An order cannot contain more than 100 products.");
        }

        if (basket.Items.Any(item =>
                item.ProductId == Guid.Empty ||
                item.Quantity <= 0))
        {
            throw new OrderRuleException(
                "The basket contains invalid items.");
        }

        if (basket.Items.Select(item => item.ProductId)
                .Distinct().Count() != basket.Items.Count)
        {
            throw new OrderRuleException(
                "The basket contains duplicate products.");
        }

        var address = request.ShippingAddress!;

        var shippingAddress = new ShippingAddress(
            address.FullName!,
            address.Street!,
            address.City!,
            address.PostalCode!,
            address.Country!,
            address.PhoneNumber!);

        var paymentOutcome = Enum.Parse<PaymentOutcome>(
            request.PaymentOutcome!,
            ignoreCase: true);

        var order = OrderEntity.Create(
            userId,
            request.CheckoutId,
            shippingAddress,
            basketVersion);

        var products = await catalogClient.GetProductsAsync(
            basket.Items.Select(item => item.ProductId).ToArray(),
            cancellationToken);

        var expected = request.ExpectedItems!.ToDictionary(i => i.ProductId);
        if (expected.Count != basket.Items.Count)
            throw new CheckoutChangedException();

        foreach (var basketItem in basket.Items)
        {
            var product = products[basketItem.ProductId];
            if (!expected.TryGetValue(basketItem.ProductId, out var line) ||
                line.Quantity != basketItem.Quantity || line.UnitPrice != product.Price)
                throw new CheckoutChangedException();

            order.AddItem(
                product.Id,
                product.Name,
                product.Price,
                basketItem.Quantity,
                basketItem.BasketItemId);
        }

        order.EnsureReadyForCheckout();

        orders.AddOrder(order, paymentOutcome);

        correlationId ??= Guid.NewGuid().ToString("N");

        await publisher.PublishAsync(
            new OrderCreated(
                order.Id,
                correlationId));

        try
        {
            await unitOfWork.SaveAsync(
                cancellationToken);
        }
        catch (OrderWriteConflictException)
        {
            var concurrentOrder = await orders.FindByCheckoutIdAsync(
                userId, request.CheckoutId, cancellationToken);

            if (concurrentOrder is not null)
            {
                await EnsureSameRequestAsync(concurrentOrder, request, cancellationToken);
                return OrderResponse.FromEntity(concurrentOrder);
            }

            var basketOrderId = await orders.FindActiveBasketOrderAsync(
                userId, basketVersion, cancellationToken);

            if (basketOrderId is Guid existingOrderId)
            {
                throw new BasketAlreadyOrderedException(existingOrderId);
            }

            throw new OrderConflictException(
                "A concurrent checkout request was detected. " +
                "Retry using the same checkout identifier.");
        }

        logger.LogInformation(
            "Order {OrderId} created with {ItemCount} items " +
            "and total {TotalAmount} {Currency}",
            order.Id,
            order.Items.Count,
            order.TotalAmount,
            order.Currency);

        return OrderResponse.FromEntity(order);
    }

    private async Task EnsureSameRequestAsync(
        OrderEntity order,
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var address = request.ShippingAddress!;

        var paymentOutcome = Enum.Parse<PaymentOutcome>(
            request.PaymentOutcome!,
            ignoreCase: true);

        var expected = request.ExpectedItems!.ToDictionary(i => i.ProductId);
        if (order.Items.Count != expected.Count ||
            order.Items.Any(i => !expected.TryGetValue(i.ProductId, out var line) ||
                i.Quantity != line.Quantity || i.UnitPrice != line.UnitPrice) ||
            await orders.GetPaymentOutcomeAsync(order.Id, cancellationToken) != paymentOutcome ||
            order.ShippingAddress.FullName != address.FullName!.Trim() ||
            order.ShippingAddress.Street != address.Street!.Trim() ||
            order.ShippingAddress.City != address.City!.Trim() ||
            order.ShippingAddress.PostalCode != address.PostalCode!.Trim() ||
            order.ShippingAddress.Country != address.Country!.Trim() ||
            order.ShippingAddress.PhoneNumber != address.PhoneNumber!.Trim())
        {
            throw new OrderConflictException(
                "The checkout identifier has already been " +
                "used with different request data.");
        }
    }
}

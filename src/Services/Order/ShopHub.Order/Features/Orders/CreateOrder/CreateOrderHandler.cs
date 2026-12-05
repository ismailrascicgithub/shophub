using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ShopHub.Common.Exceptions;
using ShopHub.Order.Domain.Enums;
using ShopHub.Order.Domain.ValueObjects;
using ShopHub.Order.Features.Orders.Shared;
using ShopHub.Order.Infrastructure.Clients;
using ShopHub.Order.Infrastructure.Persistence;
using OrderEntity = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.Order.Features.Orders.CreateOrder;

public sealed class CreateOrderHandler(
    OrderDbContext dbContext,
    BasketClient basketClient,
    CatalogClient catalogClient,
    ILogger<CreateOrderHandler> logger)
{
    public async Task<OrderResponse> HandleAsync(
        string userId,
        string authorization,
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        CreateOrderValidator.Validate(request);

        var existingOrder = await FindExistingOrderAsync(
            userId,
            request.CheckoutId,
            cancellationToken);

        if (existingOrder is not null)
        {
            EnsureSameRequest(existingOrder, request);

            return OrderResponse.FromEntity(existingOrder);
        }

        var basket = await basketClient.GetBasketAsync(
            authorization,
            cancellationToken);

        if (basket.Items.Count == 0)
        {
            throw new BusinessRuleException(
                "Cannot create an order from an empty basket.");
        }

        if (basket.Items.Count > 100)
        {
            throw new BusinessRuleException(
                "An order cannot contain more than 100 products.");
        }

        if (basket.Items.Any(item =>
                item.ProductId == Guid.Empty ||
                item.Quantity <= 0))
        {
            throw new BusinessRuleException(
                "The basket contains invalid items.");
        }

        if (basket.Items.Select(item => item.ProductId)
                .Distinct().Count() != basket.Items.Count)
        {
            throw new BusinessRuleException(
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
            paymentOutcome);

        foreach (var basketItem in basket.Items)
        {
            var product = await catalogClient.GetProductAsync(
                basketItem.ProductId,
                cancellationToken);

            order.AddItem(
                product.Id,
                product.Name,
                product.Price,
                basketItem.Quantity);
        }

        order.EnsureReadyForCheckout();

        dbContext.Orders.Add(order);

        try
        {
            await dbContext.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException
            {
                Number: 2601 or 2627
            })
        {
            dbContext.ChangeTracker.Clear();

            var concurrentOrder = await FindExistingOrderAsync(
                userId,
                request.CheckoutId,
                cancellationToken);

            if (concurrentOrder is null)
            {
                throw;
            }

            EnsureSameRequest(concurrentOrder, request);

            return OrderResponse.FromEntity(concurrentOrder);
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

    private Task<OrderEntity?> FindExistingOrderAsync(
        string userId,
        Guid checkoutId,
        CancellationToken cancellationToken)
    {
        return dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .SingleOrDefaultAsync(
                order => order.UserId == userId &&
                         order.CheckoutId == checkoutId,
                cancellationToken);
    }

    private static void EnsureSameRequest(
        OrderEntity order,
        CreateOrderRequest request)
    {
        var address = request.ShippingAddress!;

        var paymentOutcome = Enum.Parse<PaymentOutcome>(
            request.PaymentOutcome!,
            ignoreCase: true);

        if (order.RequestedPaymentOutcome != paymentOutcome ||
            order.ShippingAddress.FullName != address.FullName!.Trim() ||
            order.ShippingAddress.Street != address.Street!.Trim() ||
            order.ShippingAddress.City != address.City!.Trim() ||
            order.ShippingAddress.PostalCode != address.PostalCode!.Trim() ||
            order.ShippingAddress.Country != address.Country!.Trim() ||
            order.ShippingAddress.PhoneNumber != address.PhoneNumber!.Trim())
        {
            throw new ConflictException(
                "The checkout identifier has already been " +
                "used with different request data.");
        }
    }
}
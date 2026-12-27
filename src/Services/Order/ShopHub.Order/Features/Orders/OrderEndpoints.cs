using ShopHub.Order.Features.Orders.CreateOrder;
using ShopHub.Order.Application.Features.Orders.CreateOrder;
using ShopHub.Common.Authentication;
using ShopHub.Order.Features.Orders.GetOrderById;
using ShopHub.Order.Features.Orders.GetOrders;

namespace ShopHub.Order.Features.Orders;

public static class OrderEndpoints
{
    public static IServiceCollection AddOrderFeatures(
        this IServiceCollection services)
    {
        services.AddScoped<CreateOrderHandler>();

        return services;
    }

    public static WebApplication MapOrderEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/orders")
            .WithTags("Orders")
            .RequireAuthorization(ShopHubPolicies.Customer)
            .AddEndpointFilter<OrderErrorFilter>();

        group.MapCreateOrder();
        group.MapGetOrders();
        group.MapGetOrderById();

        return app;
    }
}
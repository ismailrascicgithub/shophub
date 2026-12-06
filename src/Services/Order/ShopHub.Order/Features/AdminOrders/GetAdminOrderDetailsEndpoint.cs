using Microsoft.EntityFrameworkCore;
using ShopHub.Common.Exceptions;
using ShopHub.Order.Infrastructure.Persistence;

namespace ShopHub.Order.Features.AdminOrders;

public static class GetAdminOrderDetailsEndpoint
{
    public static RouteGroupBuilder MapGetAdminOrderDetails(
        this RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}", HandleAsync)
            .WithName("GetAdminOrderDetails")
            .WithSummary("Get details of any customer order")
            .Produces<AdminOrderDetailsResponse>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }

    private static async Task<IResult> HandleAsync(
        Guid id,
        OrderDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .SingleOrDefaultAsync(
                order => order.Id == id,
                cancellationToken);

        if (order is null)
        {
            throw new NotFoundException("Order", id);
        }

        var shippingAddress = new AdminShippingAddressResponse(
            order.ShippingAddress.FullName,
            order.ShippingAddress.Street,
            order.ShippingAddress.City,
            order.ShippingAddress.PostalCode,
            order.ShippingAddress.Country,
            order.ShippingAddress.PhoneNumber);

        var items = order.Items
            .Select(item => new AdminOrderItemResponse(
                item.ProductId,
                item.ProductName,
                item.UnitPrice,
                item.Quantity,
                item.UnitPrice * item.Quantity))
            .ToList();

        return Results.Ok(new AdminOrderDetailsResponse(
            order.Id,
            order.UserId,
            order.Status.ToString(),
            order.TotalAmount,
            order.Currency,
            shippingAddress,
            order.FailureReason,
            order.CreatedAt,
            order.UpdatedAt,
            items));
    }
}
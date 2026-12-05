using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ShopHub.Common.Authentication;
using ShopHub.Common.Exceptions;
using ShopHub.Payment.Features.Payments.Shared;
using ShopHub.Payment.Infrastructure.Persistence;

namespace ShopHub.Payment.Features.Payments.GetPayment;

public static class GetPaymentEndpoint
{
    public static RouteGroupBuilder MapGetPayment(
        this RouteGroupBuilder group)
    {
        group.MapGet("/order/{orderId:guid}", HandleAsync)
            .WithName("GetPaymentByOrderId")
            .WithSummary("Get payment information for an order")
            .Produces<PaymentResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }

    private static async Task<IResult> HandleAsync(
        Guid orderId,
        ClaimsPrincipal principal,
        PaymentDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var userId = principal.GetRequiredUserId();

        var isAdmin = principal.IsInRole(
            ShopHubRoles.Admin);

        var payment = await dbContext.Payments
            .AsNoTracking()
            .SingleOrDefaultAsync(
                payment => payment.OrderId == orderId &&
                    (isAdmin || payment.UserId == userId),
                cancellationToken);

        if (payment is null)
        {
            throw new NotFoundException(
                "Payment for order",
                orderId);
        }

        return Results.Ok(
            PaymentResponse.FromEntity(payment));
    }
}
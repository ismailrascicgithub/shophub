using ShopHub.Order.Application.Features.Checkout;
using System.Security.Claims;
using ShopHub.Common.Authentication;
using ShopHub.Common.Exceptions;
using ShopHub.Order.Domain.Enums;

namespace ShopHub.Order.Features.AdminOrders;

public static class AdminOrderEndpoints
{
    public static WebApplication MapAdminOrderEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/admin/orders")
            .WithTags("Admin Orders")
            .RequireAuthorization(ShopHubPolicies.Admin)
            .AddEndpointFilter<OrderErrorFilter>();

        group.MapGetAdminOrders();
        group.MapGetAdminOrderDetails();
        group.MapRetryStockCommit();
        group.MapPost("/{id:guid}/cancel", CancelAsync)
            .WithName("CancelReviewedOrder")
            .Produces(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> CancelAsync(Guid id, CheckoutSagaState phase,
        ClaimsPrincipal principal, CheckoutRetry retry, CancellationToken cancellationToken)
    {
        if (!await retry.TrySendAsync(id, principal.GetRequiredUserId(), cancellationToken, phase, cancel: true))
            throw new ConflictException("Cancellation unavailable. Refresh the order and check its payment status.");

        return Results.Accepted();
    }
}

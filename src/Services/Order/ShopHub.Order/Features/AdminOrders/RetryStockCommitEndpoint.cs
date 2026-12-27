using ShopHub.Order.Application.Features.Checkout;
using System.Security.Claims;
using ShopHub.Common.Authentication;
using ShopHub.Common.Exceptions;
using ShopHub.Order.Domain.Entities;
using ShopHub.Order.Domain.Enums;

namespace ShopHub.Order.Features.AdminOrders;

public static class RetryStockCommitEndpoint
{
    public static void MapRetryStockCommit(this RouteGroupBuilder group)
    {
        group.MapPost("/{id:guid}/retry-stock-commit", HandleAsync)
            .WithName("RetryStockCommit")
            .WithSummary("Retry stock confirmation for a checkout requiring review")
            .Produces(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id:guid}/retry-checkout/{phase}", HandleCheckoutAsync)
            .WithName("RetryCheckout")
            .WithSummary("Retry the checkout phase requiring review")
            .Produces(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static Task<IResult> HandleAsync(
        Guid id,
        ClaimsPrincipal principal,
        CheckoutRetry retry,
        CancellationToken cancellationToken) =>
        RetryAsync(id, CheckoutSagaState.AwaitingStockCommit, principal, retry, cancellationToken);

    private static Task<IResult> HandleCheckoutAsync(
        Guid id,
        string phase,
        ClaimsPrincipal principal,
        CheckoutRetry retry,
        CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<CheckoutSagaState>(phase, out var state) ||
            !CheckoutSaga.SupportsRecovery(state))
        {
            throw new RequestValidationException("phase", "Unsupported checkout recovery phase.");
        }

        return RetryAsync(id, state, principal, retry, cancellationToken);
    }

    private static async Task<IResult> RetryAsync(
        Guid id,
        CheckoutSagaState phase,
        ClaimsPrincipal principal,
        CheckoutRetry retry,
        CancellationToken cancellationToken)
    {
        if (!await retry.TrySendAsync(id, principal.GetRequiredUserId(), cancellationToken, phase))
        {
            throw new ConflictException("Checkout retry is no longer available for this phase. Refresh the order status.");
        }

        return Results.Accepted();
    }
}

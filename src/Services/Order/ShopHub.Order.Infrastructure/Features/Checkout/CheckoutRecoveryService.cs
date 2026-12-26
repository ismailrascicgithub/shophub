using ShopHub.Order.Infrastructure.Features.Checkout;
using ShopHub.Order.Application.Features.Checkout;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShopHub.Order.Infrastructure.Persistence;

namespace ShopHub.Order.Infrastructure.Features.Checkout;

public sealed class CheckoutRecoveryService(
    IServiceScopeFactory scopeFactory,
    IOptions<CheckoutRecoveryOptions> options,
    ILogger<CheckoutRecoveryService> logger) : BackgroundService
{
    private const int BatchSize = 25;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.ScanInterval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                var cutoff = DateTimeOffset.UtcNow - options.Value.RetryDelay;
                var orderIds = await FindCandidatesAsync(cutoff, stoppingToken);

                foreach (var orderId in orderIds)
                {
                    await RetryAsync(orderId, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Could not scan for stalled checkouts");
            }
        }
    }

    private async Task<Guid[]> FindCandidatesAsync(
        DateTimeOffset cutoff,
        CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();

        return await db.StalledCheckouts(cutoff)
            .Where(saga => saga.AutomaticRecoveryAttempts < options.Value.MaxAutomaticAttempts)
            .OrderBy(saga => saga.LastRecoveryAttemptAt ?? saga.UpdatedAt)
            .ThenBy(saga => saga.OrderId)
            .Select(saga => saga.OrderId)
            .Take(BatchSize)
            .ToArrayAsync(cancellationToken);
    }

    private async Task RetryAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var retry = scope.ServiceProvider.GetRequiredService<CheckoutRetry>();
            await retry.TrySendAsync(orderId, administratorId: null, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Could not retry checkout for order {OrderId}", orderId);
        }
    }
}

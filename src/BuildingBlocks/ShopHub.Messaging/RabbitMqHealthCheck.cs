using System.Net.Sockets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ShopHub.Messaging;

public sealed class RabbitMqHealthCheck(
    IConfiguration configuration)
    : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var options = configuration
            .GetRequiredSection(RabbitMqOptions.SectionName)
            .Get<RabbitMqOptions>();

        if (options is null)
        {
            return HealthCheckResult.Unhealthy(
                "RabbitMQ configuration is missing.");
        }

        try
        {
            using var client = new TcpClient();

            using var timeout =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken);

            timeout.CancelAfter(TimeSpan.FromSeconds(3));

            await client.ConnectAsync(
                options.Host,
                options.Port,
                timeout.Token);

            return HealthCheckResult.Healthy(
                "RabbitMQ TCP endpoint is reachable.");
        }
        catch (Exception exception)
            when (exception is SocketException
                or OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy(
                "RabbitMQ TCP endpoint is unavailable.");
        }
    }
}
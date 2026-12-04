using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ShopHub.Common.Health;

public static class HealthCheckResponseWriter
{
    public static Task WriteResponseAsync(
        HttpContext context,
        HealthReport report)
    {
        var response = new
        {
            status = report.Status.ToString(),

            durationMs = report.TotalDuration.TotalMilliseconds,

            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,

                status = entry.Value.Status.ToString(),

                durationMs =
                    entry.Value.Duration.TotalMilliseconds
            })
        };

        return context.Response.WriteAsJsonAsync(
            response,
            context.RequestAborted);
    }
}
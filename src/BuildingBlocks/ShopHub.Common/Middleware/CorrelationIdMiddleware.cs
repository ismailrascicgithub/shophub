using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using ShopHub.Common.Correlation;
using System.Diagnostics;

namespace ShopHub.Common.Middleware;

public sealed class CorrelationIdMiddleware
{
    private const int MaxCorrelationIdLength = 64;

    private readonly RequestDelegate _next;

    private readonly ILogger<CorrelationIdMiddleware>
        _logger;

    public CorrelationIdMiddleware(
        RequestDelegate next,
        ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;

        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context,
        CorrelationContext correlationContext)
    {
        var correlationId = ResolveCorrelationId(
            context.Request.Headers[
                CorrelationHeaders.CorrelationId]);

        correlationContext.CorrelationId =
            correlationId;

        Activity.Current?.SetTag(
            "shophub.correlation_id",
            correlationId);

        context.Request.Headers[
            CorrelationHeaders.CorrelationId] =
                correlationId;

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[
                CorrelationHeaders.CorrelationId] =
                    correlationId;

            return Task.CompletedTask;
        });

        using var scope = _logger.BeginScope(
            new Dictionary<string, object>
            {
                ["CorrelationId"] = correlationId
            });

        await _next(context);
    }

    private static string ResolveCorrelationId(
        StringValues values)
    {
        if (values.Count != 1)
        {
            return GenerateCorrelationId();
        }

        var value = values[0];

        if (!IsValid(value))
        {
            return GenerateCorrelationId();
        }

        return value!;
    }

    private static bool IsValid(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            value.Length > MaxCorrelationIdLength)
        {
            return false;
        }

        foreach (var character in value)
        {
            var validCharacter =
                char.IsAsciiLetterOrDigit(character) ||
                character == '-' ||
                character == '_' ||
                character == '.';

            if (!validCharacter)
            {
                return false;
            }
        }

        return true;
    }

    private static string GenerateCorrelationId()
    {
        return Guid.NewGuid().ToString("N");
    }
}
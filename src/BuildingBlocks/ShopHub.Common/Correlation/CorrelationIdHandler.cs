using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace ShopHub.Common.Correlation;

public sealed class CorrelationIdHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor
        _httpContextAccessor;

    public CorrelationIdHandler(
        IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var correlationContext = _httpContextAccessor
            .HttpContext?
            .RequestServices
            .GetService<CorrelationContext>();

        var correlationId =
            correlationContext?.CorrelationId;

        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            request.Headers.Remove(
                CorrelationHeaders.CorrelationId);

            request.Headers.TryAddWithoutValidation(
                CorrelationHeaders.CorrelationId,
                correlationId);
        }

        return base.SendAsync(
            request,
            cancellationToken);
    }
}
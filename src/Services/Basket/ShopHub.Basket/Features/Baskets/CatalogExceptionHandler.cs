using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ShopHub.Basket.Application.Catalog;

namespace ShopHub.Basket.Features.Baskets;

public sealed class CatalogExceptionHandler(
    ILogger<CatalogExceptionHandler> logger,
    IProblemDetailsService problemDetailsService)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not CatalogUnavailableException)
        {
            return false;
        }

        logger.LogWarning(
            "Basket operation failed because Catalog Service is unavailable");

        httpContext.Response.StatusCode =
            StatusCodes.Status503ServiceUnavailable;

        var problemDetails = new ProblemDetails
        {
            Type = "about:blank",
            Title = "Catalog Service unavailable",
            Status = StatusCodes.Status503ServiceUnavailable,
            Detail = "Product information is temporarily unavailable. Please try again later.",
            Instance = httpContext.Request.Path
        };

        var written =
            await problemDetailsService.TryWriteAsync(
                new ProblemDetailsContext
                {
                    HttpContext = httpContext,
                    ProblemDetails = problemDetails
                });

        if (!written)
        {
            await httpContext.Response.WriteAsJsonAsync(
                problemDetails,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: cancellationToken);
        }

        return true;
    }
}

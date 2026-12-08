using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ShopHub.Inventory.Application.Catalog;

namespace ShopHub.Inventory.Features.Stock;

public sealed class CatalogExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<CatalogExceptionHandler> logger)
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
            exception,
            "Inventory operation failed because Catalog is unavailable");

        httpContext.Response.StatusCode =
            StatusCodes.Status503ServiceUnavailable;

        var problem = new ProblemDetails
        {
            Type = "about:blank",
            Title = "Catalog Service unavailable",
            Status = StatusCodes.Status503ServiceUnavailable,
            Detail = "Product validation is temporarily unavailable.",
            Instance = httpContext.Request.Path
        };

        var written =
            await problemDetailsService.TryWriteAsync(
                new ProblemDetailsContext
                {
                    HttpContext = httpContext,
                    ProblemDetails = problem
                });

        if (!written)
        {
            await httpContext.Response.WriteAsJsonAsync(
                problem,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: cancellationToken);
        }

        return true;
    }
}

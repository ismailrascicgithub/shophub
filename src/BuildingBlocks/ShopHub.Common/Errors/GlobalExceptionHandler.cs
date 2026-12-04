using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ShopHub.Common.Exceptions;

namespace ShopHub.Common.Errors;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var statusCode = exception switch
        {
            RequestValidationException =>
                StatusCodes.Status400BadRequest,

            BadHttpRequestException badRequest =>
                badRequest.StatusCode,

            NotFoundException =>
                StatusCodes.Status404NotFound,

            ConflictException =>
                StatusCodes.Status409Conflict,

            BusinessRuleException =>
                StatusCodes.Status422UnprocessableEntity,

            _ => StatusCodes.Status500InternalServerError
        };

        if (statusCode >= 500)
        {
            logger.LogError(
                exception,
                "Unhandled exception for {Method} {Path}",
                httpContext.Request.Method,
                httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning(
                "Request failed with status {StatusCode} and exception {ExceptionType}",
                statusCode,
                exception.GetType().Name);
        }

        var message = statusCode >= 500
            ? "An unexpected error occurred."
            : exception is BadHttpRequestException
                ? "The request is invalid."
                : exception.Message;

        httpContext.Response.StatusCode = statusCode;

        await httpContext.Response.WriteAsJsonAsync(
            new
            {
                status = statusCode,
                message
            },
            cancellationToken);

        return true;
    }
}
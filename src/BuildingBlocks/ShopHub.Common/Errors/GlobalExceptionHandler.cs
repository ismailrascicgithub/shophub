using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using ShopHub.Common.Exceptions;

namespace ShopHub.Common.Errors;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IProblemDetailsService problemDetailsService)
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

            DependencyUnavailableException =>
                StatusCodes.Status503ServiceUnavailable,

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

        ProblemDetails problemDetails;

        if (exception is RequestValidationException validationException)
        {
            problemDetails = new ValidationProblemDetails(
                validationException.Errors)
            {
                Title = "Validation failed",
                Status = statusCode,
                Detail = validationException.Message
            };
        }
        else
        {
            problemDetails = new ProblemDetails
            {
                Title = ReasonPhrases.GetReasonPhrase(statusCode),
                Status = statusCode,

                Detail = statusCode >= 500
                    ? "An unexpected error occurred."
                    : exception is BadHttpRequestException
                        ? "The request is invalid."
                        : exception.Message
            };
        }

        problemDetails.Type = "about:blank";
        problemDetails.Instance = httpContext.Request.Path;

        httpContext.Response.StatusCode = statusCode;

        var written = await problemDetailsService.TryWriteAsync(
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
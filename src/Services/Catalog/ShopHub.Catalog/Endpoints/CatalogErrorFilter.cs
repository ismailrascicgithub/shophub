using ShopHub.Catalog.Application.Contracts;

namespace ShopHub.Catalog.Endpoints;

internal sealed class CatalogErrorFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (Domain.ProductRuleException exception)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { [exception.Field] = [exception.Message] });
        }
        catch (CatalogValidationException exception)
        {
            return Results.ValidationProblem(exception.Errors);
        }
        catch (CatalogNotFoundException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: exception.Message);
        }
        catch (CatalogConflictException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                title: exception.Message, detail: exception.Detail);
        }
    }
}

using ShopHub.Common.Exceptions;
using ShopHub.Order.Application;
using ShopHub.Order.Domain;

namespace ShopHub.Order.Features;

internal sealed class OrderErrorFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (OrderValidationException exception)
        {
            throw new RequestValidationException(exception.Errors);
        }
        catch (OrderRuleException exception)
        {
            throw new BusinessRuleException(exception.Message);
        }
        catch (OrderConflictException exception)
        {
            throw new ConflictException(exception.Message);
        }
        catch (OrderDependencyException exception)
        {
            throw new DependencyUnavailableException(exception.Message);
        }
        catch (OrderNotFoundException exception)
        {
            throw new NotFoundException(exception.Resource, exception.Id);
        }
    }
}

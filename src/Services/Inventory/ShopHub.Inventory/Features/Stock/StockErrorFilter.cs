using ShopHub.Inventory.Application;
using ShopHub.Common.Exceptions;
using ShopHub.Inventory.Domain;

namespace ShopHub.Inventory.Features.Stock;

internal sealed class StockErrorFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (StockValidationException exception)
        {
            throw new RequestValidationException(exception.Field, exception.Message);
        }
        catch (StockNotFoundException exception)
        {
            throw new NotFoundException(exception.Resource, exception.ResourceId);
        }
        catch (StockConflictException exception)
        {
            throw new ConflictException(exception.Message);
        }
        catch (StockRuleException exception)
        {
            throw new BusinessRuleException(exception.Message);
        }
    }
}

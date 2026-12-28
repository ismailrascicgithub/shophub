using ShopHub.Basket.Application.Features.Baskets;
using ShopHub.Common.Exceptions;
using ShopHub.Basket.Domain;

namespace ShopHub.Basket.Features.Baskets;

internal sealed class BasketErrorFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (StockUnavailableException exception)
        {
            throw new DependencyUnavailableException(exception.Message);
        }
        catch (BasketValidationException exception)
        {
            throw new RequestValidationException(exception.Errors);
        }
        catch (BasketItemNotFoundException exception)
        {
            throw new NotFoundException("Basket item", exception.ProductId);
        }
        catch (BasketConflictException exception)
        {
            throw new ConflictException(exception.Message);
        }
        catch (BasketBusinessRuleException exception)
        {
            throw new BusinessRuleException(exception.Message);
        }
    }
}

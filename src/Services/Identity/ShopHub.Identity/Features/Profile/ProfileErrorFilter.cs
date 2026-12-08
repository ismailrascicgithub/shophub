using ShopHub.Common.Exceptions;
using ShopHub.Identity.Features.Profile.Shared;

namespace ShopHub.Identity.Features.Profile;

internal sealed class ProfileErrorFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (ProfileValidationException exception)
        {
            throw new RequestValidationException(exception.Errors);
        }
        catch (ProfileClaimsException exception)
        {
            throw new BusinessRuleException(exception.Message);
        }
        catch (ProfileConflictException exception)
        {
            throw new ConflictException(exception.Message);
        }
    }
}

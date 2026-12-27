using ShopHub.Identity.Features.Profile.UpdateProfile;
using ShopHub.Identity.Application.Features.Profile.Shared;
using ShopHub.Common.Authentication;
using ShopHub.Identity.Features.Profile.GetProfile;

namespace ShopHub.Identity.Features.Profile;

public static class ProfileEndpoints
{
    public static IServiceCollection AddProfileFeature(
        this IServiceCollection services)
    {
        services.AddScoped<UserProfileService>();

        return services;
    }

    public static IEndpointRouteBuilder MapProfileEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/identity")
            .WithTags("Identity")
            .AddEndpointFilter<ProfileErrorFilter>()
            .RequireAuthorization(
                ShopHubPolicies.Customer);

        group.MapGetProfile();

        group.MapUpdateProfile();

        return app;
    }
}

using System.Security.Claims;
using ShopHub.Identity.Features.Profile.Shared;

namespace ShopHub.Identity.Features.Profile.GetProfile;

public static class GetProfileEndpoint
{
    public static RouteGroupBuilder MapGetProfile(
        this RouteGroupBuilder group)
    {
        group.MapGet("/me", HandleAsync)
            .WithName("GetCurrentUserProfile")
            .WithSummary("Get the current user profile")
            .Produces<UserProfileResponse>(
                StatusCodes.Status200OK)
            .ProducesProblem(
                StatusCodes.Status401Unauthorized)
            .ProducesProblem(
                StatusCodes.Status403Forbidden);

        return group;
    }

    private static async Task<IResult> HandleAsync(
        ClaimsPrincipal principal,
        UserProfileService profileService,
        CancellationToken cancellationToken)
    {
        var profile =
            await profileService.GetOrCreateAsync(
                principal.ToProfileIdentity(),
                cancellationToken);

        return Results.Ok(
            UserProfileResponse.FromEntity(profile));
    }
}

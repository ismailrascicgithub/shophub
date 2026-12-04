using System.Security.Claims;
using ShopHub.Identity.Features.Profile.Shared;
using ShopHub.Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using ShopHub.Common.Exceptions;

namespace ShopHub.Identity.Features.Profile.UpdateProfile;

public static class UpdateProfileEndpoint
{
    public static RouteGroupBuilder MapUpdateProfile(
        this RouteGroupBuilder group)
    {
        group.MapPut("/me", HandleAsync)
            .WithName("UpdateCurrentUserProfile")
            .WithSummary("Update the current user profile")
            .Produces<UserProfileResponse>(
                StatusCodes.Status200OK)
            .ProducesValidationProblem(
                StatusCodes.Status400BadRequest)
            .ProducesProblem(
                StatusCodes.Status401Unauthorized)
            .ProducesProblem(
                StatusCodes.Status403Forbidden);

        return group;
    }

    private static async Task<IResult> HandleAsync(
        UpdateProfileRequest request,
        ClaimsPrincipal principal,
        UserProfileService profileService,
        IdentityDbContext dbContext,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        UpdateProfileValidator.Validate(request);

        var profile =
            await profileService.GetOrCreateAsync(
                principal,
                cancellationToken);

        profile.UpdatePhoneNumber(
            request.PhoneNumber);

        try
        {
            await dbContext.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "The user profile was modified concurrently. Retry the request.");
        }

        var logger =
            loggerFactory.CreateLogger(
                nameof(UpdateProfileEndpoint));

        logger.LogInformation(
            "Application user profile updated for {UserId}",
            profile.KeycloakUserId);

        return Results.Ok(
            UserProfileResponse.FromEntity(profile));
    }
}
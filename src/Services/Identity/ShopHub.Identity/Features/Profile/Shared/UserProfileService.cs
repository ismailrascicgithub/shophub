using System.Security.Claims;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ShopHub.Common.Authentication;
using ShopHub.Common.Exceptions;
using ShopHub.Identity.Domain.Entities;
using ShopHub.Identity.Infrastructure.Persistence;

namespace ShopHub.Identity.Features.Profile.Shared;

public sealed class UserProfileService(
    IdentityDbContext dbContext,
    ILogger<UserProfileService> logger)
{
    public async Task<UserProfile> GetOrCreateAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var userId =
            principal.GetRequiredUserId();

        var existingProfile =
            await dbContext.UserProfiles
                .SingleOrDefaultAsync(
                    profile =>
                        profile.KeycloakUserId == userId,
                    cancellationToken);

        if (existingProfile is not null)
        {
            return existingProfile;
        }

        var firstName = principal.GetFirstName();
        var lastName = principal.GetLastName();
        var email = principal.GetEmail();

        if (firstName.Length > 100 ||
            lastName.Length > 100 ||
            email.Length > 320)
        {
            throw new BusinessRuleException(
                "Identity profile claims exceed supported lengths.");
        }

        var profile = UserProfile.Create(
            userId,
            firstName,
            lastName,
            email);

        dbContext.UserProfiles.Add(profile);

        try
        {
            await dbContext.SaveChangesAsync(
                cancellationToken);

            logger.LogInformation(
                "Application user profile created for {UserId}",
                userId);

            return profile;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException
            {
                Number: 2601 or 2627
            })
        {
            dbContext.Entry(profile).State =
                EntityState.Detached;

            var concurrentProfile =
                await dbContext.UserProfiles
                    .SingleOrDefaultAsync(
                        item =>
                            item.KeycloakUserId == userId,
                        cancellationToken);

            if (concurrentProfile is null)
            {
                throw;
            }

            return concurrentProfile;
        }
    }
}
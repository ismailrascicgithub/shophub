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
        var userId = principal.GetRequiredUserId();

        var firstName = principal.GetFirstName();

        var lastName = principal.GetLastName();

        var email = principal.GetEmail();

        var tokenIssuedAt = principal.GetIssuedAt();

        ValidateIdentityClaims(
            firstName,
            lastName,
            email);

        var profile =
            await dbContext.UserProfiles
                .SingleOrDefaultAsync(
                    item => item.KeycloakUserId == userId,
                    cancellationToken);

        if (profile is not null)
        {
            return await SynchronizeAsync(
                profile,
                firstName,
                lastName,
                email,
                tokenIssuedAt,
                cancellationToken);
        }

        profile = UserProfile.Create(
            userId,
            firstName,
            lastName,
            email,
            tokenIssuedAt);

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

            return await SynchronizeAsync(
                concurrentProfile,
                firstName,
                lastName,
                email,
                tokenIssuedAt,
                cancellationToken);
        }
    }

    private async Task<UserProfile> SynchronizeAsync(
        UserProfile profile,
        string firstName,
        string lastName,
        string email,
        long tokenIssuedAt,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var changed = profile.SynchronizeIdentity(
                firstName,
                lastName,
                email,
                tokenIssuedAt);

            if (!changed)
            {
                return profile;
            }

            try
            {
                await dbContext.SaveChangesAsync(
                    cancellationToken);

                logger.LogDebug(
                    "Identity claims synchronized for {UserId}",
                    profile.KeycloakUserId);

                return profile;
            }
            catch (DbUpdateConcurrencyException)
            {
                await dbContext.Entry(profile)
                    .ReloadAsync(cancellationToken);

                if (dbContext.Entry(profile).State ==
                    EntityState.Detached)
                {
                    throw new ConflictException(
                        "The user profile no longer exists.");
                }
            }
        }

        throw new ConflictException(
            "The user profile was modified concurrently. Retry the request.");
    }

    private static void ValidateIdentityClaims(
        string firstName,
        string lastName,
        string email)
    {
        if (firstName.Length > 100 ||
            lastName.Length > 100 ||
            email.Length > 320)
        {
            throw new BusinessRuleException(
                "Identity profile claims exceed supported lengths.");
        }
    }
}
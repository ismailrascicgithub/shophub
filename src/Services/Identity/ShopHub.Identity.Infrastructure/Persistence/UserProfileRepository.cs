using ShopHub.Identity.Application.Features.Profile.Shared;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShopHub.Identity.Domain.Entities;

namespace ShopHub.Identity.Infrastructure.Persistence;

internal sealed class UserProfileRepository(
    IdentityDbContext dbContext,
    ILogger<UserProfileRepository> logger) : IUserProfileRepository
{
    public Task<UserProfile?> FindAsync(string userId, CancellationToken cancellationToken) =>
        dbContext.UserProfiles.SingleOrDefaultAsync(profile => profile.KeycloakUserId == userId, cancellationToken);

    public async Task<UserProfile> InsertOrLoadAsync(UserProfile profile, CancellationToken cancellationToken)
    {
        dbContext.UserProfiles.Add(profile);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            dbContext.Entry(profile).State = EntityState.Detached;
            var concurrentProfile = await FindAsync(profile.KeycloakUserId, cancellationToken);
            if (concurrentProfile is null)
            {
                throw;
            }

            return concurrentProfile;
        }

        logger.LogInformation("Application user profile created for {UserId}", profile.KeycloakUserId);
        return profile;
    }

    public async Task<bool> TrySaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public async Task<bool> TryReloadAsync(UserProfile profile, CancellationToken cancellationToken)
    {
        var entry = dbContext.Entry(profile);
        await entry.ReloadAsync(cancellationToken);
        return entry.State != EntityState.Detached;
    }
}

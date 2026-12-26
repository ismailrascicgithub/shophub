using ShopHub.Identity.Application.Features.Profile.UpdateProfile;
using ShopHub.Identity.Domain.Entities;

namespace ShopHub.Identity.Application.Features.Profile.Shared;

public sealed class UserProfileService(IUserProfileRepository repository)
{
    public async Task<UserProfile> GetOrCreateAsync(
        ProfileIdentity identity, CancellationToken cancellationToken)
    {
        ValidateIdentity(identity);
        var profile = await repository.FindAsync(identity.UserId, cancellationToken);
        if (profile is null)
        {
            profile = UserProfile.Create(
                identity.UserId, identity.FirstName, identity.LastName,
                identity.Email, identity.TokenIssuedAt);
            profile = await repository.InsertOrLoadAsync(profile, cancellationToken);
        }

        return await SynchronizeAsync(profile, identity, cancellationToken);
    }

    public async Task<UserProfile> UpdateAsync(
        ProfileIdentity identity, UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        UpdateProfileValidator.Validate(request);
        var profile = await GetOrCreateAsync(identity, cancellationToken);
        profile.UpdatePhoneNumber(request.PhoneNumber);

        if (!await repository.TrySaveAsync(cancellationToken))
        {
            throw ConcurrentUpdate();
        }

        return profile;
    }

    private async Task<UserProfile> SynchronizeAsync(
        UserProfile profile, ProfileIdentity identity, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            if (!profile.SynchronizeIdentity(
                    identity.FirstName, identity.LastName, identity.Email, identity.TokenIssuedAt) ||
                await repository.TrySaveAsync(cancellationToken))
            {
                return profile;
            }

            if (!await repository.TryReloadAsync(profile, cancellationToken))
            {
                throw new ProfileConflictException("The user profile no longer exists.");
            }
        }

        throw ConcurrentUpdate();
    }

    private static void ValidateIdentity(ProfileIdentity identity)
    {
        if (identity.FirstName.Length > 100 || identity.LastName.Length > 100 || identity.Email.Length > 320)
        {
            throw new ProfileClaimsException("Identity profile claims exceed supported lengths.");
        }
    }

    private static ProfileConflictException ConcurrentUpdate() =>
        new("The user profile was modified concurrently. Retry the request.");
}

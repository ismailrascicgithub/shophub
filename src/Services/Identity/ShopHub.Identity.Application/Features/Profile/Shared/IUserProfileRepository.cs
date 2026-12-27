using ShopHub.Identity.Domain.Entities;

namespace ShopHub.Identity.Application.Features.Profile.Shared;

public interface IUserProfileRepository
{
    Task<UserProfile?> FindAsync(string userId, CancellationToken cancellationToken);
    Task<UserProfile> InsertOrLoadAsync(UserProfile profile, CancellationToken cancellationToken);
    Task<bool> TrySaveAsync(CancellationToken cancellationToken);
    Task<bool> TryReloadAsync(UserProfile profile, CancellationToken cancellationToken);
}

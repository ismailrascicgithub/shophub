using ShopHub.Identity.Domain.Entities;

namespace ShopHub.Identity.Application.Features.Profile.Shared;

public sealed record UserProfileResponse(
    Guid Id,
    string UserId,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static UserProfileResponse FromEntity(
        UserProfile profile)
    {
        return new UserProfileResponse(
            profile.Id,
            profile.KeycloakUserId,
            profile.FirstName,
            profile.LastName,
            profile.Email,
            profile.PhoneNumber,
            profile.CreatedAt,
            profile.UpdatedAt);
    }
}
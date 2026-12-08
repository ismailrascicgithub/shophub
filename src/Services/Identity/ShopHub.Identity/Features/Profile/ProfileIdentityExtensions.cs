using System.Security.Claims;
using ShopHub.Common.Authentication;
using ShopHub.Identity.Features.Profile.Shared;

namespace ShopHub.Identity.Features.Profile;

internal static class ProfileIdentityExtensions
{
    public static ProfileIdentity ToProfileIdentity(this ClaimsPrincipal principal) =>
        new(principal.GetRequiredUserId(), principal.GetFirstName(), principal.GetLastName(),
            principal.GetEmail(), principal.GetIssuedAt());
}

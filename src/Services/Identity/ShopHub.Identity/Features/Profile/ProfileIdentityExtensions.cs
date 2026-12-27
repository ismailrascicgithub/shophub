using ShopHub.Identity.Application.Features.Profile.Shared;
using System.Security.Claims;
using ShopHub.Common.Authentication;

namespace ShopHub.Identity.Features.Profile;

internal static class ProfileIdentityExtensions
{
    public static ProfileIdentity ToProfileIdentity(this ClaimsPrincipal principal) =>
        new(principal.GetRequiredUserId(), principal.GetFirstName(), principal.GetLastName(),
            principal.GetEmail(), principal.GetIssuedAt());
}

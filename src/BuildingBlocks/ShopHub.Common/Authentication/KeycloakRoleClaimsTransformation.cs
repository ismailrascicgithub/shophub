using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;

namespace ShopHub.Common.Authentication;

public sealed class KeycloakRoleClaimsTransformation
    : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(
        ClaimsPrincipal principal)
    {
        if (principal.Identity is not ClaimsIdentity identity ||
            !identity.IsAuthenticated)
        {
            return Task.FromResult(principal);
        }

        var realmAccess =
            principal.FindFirst(KeycloakClaims.RealmAccess);

        if (realmAccess is null)
        {
            return Task.FromResult(principal);
        }

        try
        {
            using var document =
                JsonDocument.Parse(realmAccess.Value);

            if (document.RootElement.ValueKind !=
                    JsonValueKind.Object ||
                !document.RootElement.TryGetProperty(
                    "roles",
                    out var roles) ||
                roles.ValueKind != JsonValueKind.Array)
            {
                return Task.FromResult(principal);
            }

            foreach (var role in roles.EnumerateArray())
            {
                if (role.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                var roleName = role.GetString();

                if (roleName is not
                    (ShopHubRoles.Customer or ShopHubRoles.Admin))
                {
                    continue;
                }

                if (!identity.HasClaim(
                    identity.RoleClaimType,
                    roleName))
                {
                    identity.AddClaim(
                        new Claim(
                            identity.RoleClaimType,
                            roleName));
                }
            }
        }
        catch (JsonException)
        {
            // Invalid role data does not grant permissions.
        }

        return Task.FromResult(principal);
    }
}
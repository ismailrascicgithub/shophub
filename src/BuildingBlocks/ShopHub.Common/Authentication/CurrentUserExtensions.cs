using System.Security.Claims;

namespace ShopHub.Common.Authentication;

public static class CurrentUserExtensions
{
    public static string GetRequiredUserId(
        this ClaimsPrincipal principal)
    {
        var userId =
            principal.FindFirstValue(
                KeycloakClaims.Subject);

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new InvalidOperationException(
                "Authenticated user subject is missing.");
        }

        return userId;
    }

    public static string GetFirstName(
        this ClaimsPrincipal principal)
    {
        return principal.FindFirstValue(
            KeycloakClaims.FirstName)
            ?? string.Empty;
    }

    public static string GetLastName(
        this ClaimsPrincipal principal)
    {
        return principal.FindFirstValue(
            KeycloakClaims.LastName)
            ?? string.Empty;
    }

    public static string GetEmail(
        this ClaimsPrincipal principal)
    {
        return principal.FindFirstValue(
            KeycloakClaims.Email)
            ?? string.Empty;
    }

    public static long GetIssuedAt(
    this ClaimsPrincipal principal)
    {
        var value =
            principal.FindFirstValue(
                KeycloakClaims.IssuedAt);

        if (!long.TryParse(
                value,
                System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture,
                out var issuedAt) ||
            issuedAt <= 0)
        {
            throw new InvalidOperationException(
                "Access token issued-at claim is invalid.");
        }

        return issuedAt;
    }

}
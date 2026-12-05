using System.Security.Claims;

namespace ShopHub.Basket.Features.Baskets;

internal static class CurrentUser
{
    public static string? GetUserId(
        ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var userId =
            principal.FindFirstValue("sub")
            ?? principal.FindFirstValue(
                ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId) ||
            userId.Length > 255)
        {
            return null;
        }

        return userId;
    }
}
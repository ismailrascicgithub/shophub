using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace ShopHub.Common.Authentication;

public static class AuthorizationExtensions
{
    public static WebApplicationBuilder AddShopHubAuthorization(
        this WebApplicationBuilder builder)
    {
        builder.Services.AddTransient<
            IClaimsTransformation,
            KeycloakRoleClaimsTransformation>();

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(
                ShopHubPolicies.Customer,
                policy =>
                {
                    policy.RequireAuthenticatedUser();

                    policy.RequireRole(
                        ShopHubRoles.Customer);
                });

            options.AddPolicy(
                ShopHubPolicies.Admin,
                policy =>
                {
                    policy.RequireAuthenticatedUser();

                    policy.RequireRole(
                        ShopHubRoles.Admin);
                });
        });

        return builder;
    }
}
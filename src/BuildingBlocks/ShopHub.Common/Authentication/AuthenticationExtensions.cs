using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace ShopHub.Common.Authentication;

public static class AuthenticationExtensions
{
    public static WebApplicationBuilder AddShopHubAuthentication(
        this WebApplicationBuilder builder)
    {
        var configuration = builder.Configuration
            .GetRequiredSection(KeycloakOptions.SectionName)
            .Get<KeycloakOptions>()
            ?? throw new InvalidOperationException(
                "Authentication configuration is missing.");

        if (string.IsNullOrWhiteSpace(configuration.Authority) ||
            string.IsNullOrWhiteSpace(configuration.MetadataAddress) ||
            string.IsNullOrWhiteSpace(configuration.Audience))
        {
            throw new InvalidOperationException(
                "Keycloak authentication configuration is invalid.");
        }

        builder.Services
            .AddAuthentication(
                JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority =
                    configuration.Authority;

                options.MetadataAddress =
                    configuration.MetadataAddress;

                options.Audience =
                    configuration.Audience;

                options.RequireHttpsMetadata =
                    configuration.RequireHttpsMetadata;

                options.MapInboundClaims = false;

                options.SaveToken = false;

                options.IncludeErrorDetails = false;

                options.TokenValidationParameters =
                    new TokenValidationParameters
                    {
                        ValidateIssuer = true,

                        ValidIssuer =
                            configuration.Authority,

                        ValidateAudience = true,

                        ValidAudience =
                            configuration.Audience,

                        ValidateLifetime = true,

                        ValidateIssuerSigningKey = true,

                        RequireSignedTokens = true,

                        RequireExpirationTime = true,

                        ClockSkew =
                            TimeSpan.FromSeconds(30),

                        NameClaimType =
                            KeycloakClaims.Username,

                        RoleClaimType =
                            KeycloakClaims.Role
                    };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        var principal = context.Principal;

                        var subject = principal?
                            .FindFirst(KeycloakClaims.Subject)?
                            .Value;

                        var issuedAt = principal?
                            .FindFirst(KeycloakClaims.IssuedAt)?
                            .Value;

                        if (string.IsNullOrWhiteSpace(subject) ||
                            subject.Length > 255)
                        {
                            context.Fail(
                                "The access token has an invalid subject.");
                        }
                        else if (!long.TryParse(
                                     issuedAt,
                                     out var issuedAtValue) ||
                                 issuedAtValue <= 0)
                        {
                            context.Fail(
                                "The access token has an invalid issued-at claim.");
                        }

                        return Task.CompletedTask;
                    }
                };
            });


        return builder;
    }
}
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using ShopHub.Identity.Features.Profile.Shared;
using ShopHub.Persistence.Extensions;

namespace ShopHub.Identity.Infrastructure.Persistence;

public static class IdentityPersistenceExtensions
{
    public static void AddIdentityPersistence(this WebApplicationBuilder builder)
    {
        builder.AddSqlServerPersistence<IdentityDbContext>();
        builder.Services.AddScoped<IUserProfileRepository, UserProfileRepository>();
    }

    public static Task ApplyIdentityMigrationsAsync(this WebApplication app) =>
        app.ApplyDatabaseMigrationsAsync<IdentityDbContext>();
}

using Microsoft.AspNetCore.Builder;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShopHub.Identity.Application.Features.Profile.Shared;
using ShopHub.Identity.Domain.Entities;
using ShopHub.Identity.Infrastructure.Persistence;

namespace ShopHub.Identity.IntegrationTests;

public sealed class UserProfileTests : IAsyncLifetime
{
    private readonly string user = Guid.NewGuid().ToString("N");
    private WebApplication app = null!;

    public async Task InitializeAsync()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("SHOPHUB_IDENTITY_TEST_CONNECTION"));
        if (connection.InitialCatalog != "IdentityTestDb")
            throw new InvalidOperationException("SHOPHUB_IDENTITY_TEST_CONNECTION must target IdentityTestDb.");

        var builder = WebApplication.CreateBuilder();
        builder.Configuration["ConnectionStrings:Database"] = connection.ConnectionString;
        builder.AddIdentityPersistence();
        app = builder.Build();
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (app is null) return;
        await using var application = app;
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        await db.UserProfiles.Where(x => x.KeycloakUserId == user).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task ConcurrentFirstSignInsReturnOnePersistedProfile()
    {
        await using var a = app.Services.CreateAsyncScope();
        await using var b = app.Services.CreateAsyncScope();
        var profiles = await Task.WhenAll(
            a.ServiceProvider.GetRequiredService<IUserProfileRepository>().InsertOrLoadAsync(NewProfile(), default),
            b.ServiceProvider.GetRequiredService<IUserProfileRepository>().InsertOrLoadAsync(NewProfile(), default));

        var db = a.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var saved = await db.UserProfiles.AsNoTracking().SingleAsync(x => x.KeycloakUserId == user);
        Assert.All(profiles, profile => Assert.Equal(saved.Id, profile.Id));
    }

    [Fact]
    public async Task StaleIdentityUpdateCannotOverwriteNewerToken()
    {
        await using var a = app.Services.CreateAsyncScope();
        await using var b = app.Services.CreateAsyncScope();
        var first = a.ServiceProvider.GetRequiredService<IUserProfileRepository>();
        var second = b.ServiceProvider.GetRequiredService<IUserProfileRepository>();
        var current = await first.InsertOrLoadAsync(NewProfile(), default);
        var stale = await second.FindAsync(user, default);
        Assert.NotNull(stale);

        current.SynchronizeIdentity("New", "User", current.Email, 3);
        Assert.True(await first.TrySaveAsync(default));
        stale.SynchronizeIdentity("Old", "User", stale.Email, 2);
        Assert.False(await second.TrySaveAsync(default));
        Assert.True(await second.TryReloadAsync(stale, default));
        Assert.Equal("New", stale.FirstName);
        Assert.Equal(3, stale.LastIdentityTokenIssuedAt);
        Assert.False(stale.SynchronizeIdentity("Old", "User", stale.Email, 2));
    }

    private UserProfile NewProfile() => UserProfile.Create(user, "Initial", "User", $"{user}@example.com", 1);
}

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using ShopHub.Gateway.Extensions;

namespace ShopHub.UnitTests;

public sealed class GatewayRouteConfigurationTests
{
    [Theory]
    [InlineData(null, "does not define an authorization policy")]
    [InlineData("UnsupportedPolicy", "unsupported policy")]
    public void InvalidAuthorizationPolicyIsRejectedAtStartup(string? policy, string expectedError)
    {
        var builder = CreateBuilder(policy, "GET");

        var error = Assert.Throws<InvalidOperationException>(() => builder.AddShopHubReverseProxy());

        Assert.Contains(expectedError, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RouteWithoutAnExplicitHttpMethodIsRejectedAtStartup()
    {
        var builder = CreateBuilder("AdminPolicy", null);

        var error = Assert.Throws<InvalidOperationException>(() => builder.AddShopHubReverseProxy());

        Assert.Contains("HTTP methods", error.Message);
    }

    [Theory]
    [InlineData("anonymous")]
    [InlineData("CustomerPolicy")]
    [InlineData("AdminPolicy")]
    public void ExplicitAuthorizationPolicyAndMethodAreAccepted(string policy)
    {
        var builder = CreateBuilder(policy, "GET");

        Assert.Same(builder, builder.AddShopHubReverseProxy());
    }

    private static WebApplicationBuilder CreateBuilder(string? policy, string? method)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ReverseProxy:Routes:orders:ClusterId"] = "orders",
            ["ReverseProxy:Routes:orders:Match:Path"] = "/api/orders",
            ["ReverseProxy:Routes:orders:Match:Methods:0"] = method,
            ["ReverseProxy:Routes:orders:AuthorizationPolicy"] = policy,
            ["ReverseProxy:Clusters:orders:Destinations:order:Address"] = "http://order:8080/"
        }.Where(entry => entry.Value is not null));
        return builder;
    }
}

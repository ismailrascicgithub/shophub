using System.Diagnostics;

namespace ShopHub.Observability.Tracing;

public static class ShopHubActivitySource
{
    public const string Name = "ShopHub";

    public static readonly ActivitySource Source =
        new(Name);
}
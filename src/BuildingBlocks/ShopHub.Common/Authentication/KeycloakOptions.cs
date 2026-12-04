namespace ShopHub.Common.Authentication;

public sealed class KeycloakOptions
{
    public const string SectionName = "Authentication";

    public string Authority { get; set; } = string.Empty;

    public string MetadataAddress { get; set; } = string.Empty;

    public string Audience { get; set; } = "shophub-api";

    public bool RequireHttpsMetadata { get; set; } = true;
}
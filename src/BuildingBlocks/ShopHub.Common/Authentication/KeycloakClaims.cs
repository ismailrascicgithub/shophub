namespace ShopHub.Common.Authentication;

public static class KeycloakClaims
{
    public const string Subject = "sub";

    public const string Username = "preferred_username";

    public const string Email = "email";

    public const string FirstName = "given_name";

    public const string LastName = "family_name";

    public const string RealmAccess = "realm_access";

    public const string Role = "role";

    public const string IssuedAt = "iat";
}
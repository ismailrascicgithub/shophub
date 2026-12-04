namespace ShopHub.Identity.Domain.Entities;

public sealed class UserProfile
{
    private UserProfile()
    {
    }

    public Guid Id { get; private set; }

    public string KeycloakUserId { get; private set; }
        = string.Empty;

    public string FirstName { get; private set; }
        = string.Empty;

    public string LastName { get; private set; }
        = string.Empty;

    public string Email { get; private set; }
        = string.Empty;

    public string? PhoneNumber { get; private set; }

    public long LastIdentityTokenIssuedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static UserProfile Create(
        string keycloakUserId,
        string firstName,
        string lastName,
        string email,
        long tokenIssuedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            keycloakUserId);

        var now = DateTimeOffset.UtcNow;

        return new UserProfile
        {
            Id = Guid.NewGuid(),

            KeycloakUserId = keycloakUserId,

            FirstName = firstName.Trim(),

            LastName = lastName.Trim(),

            Email = email.Trim(),

            LastIdentityTokenIssuedAt = tokenIssuedAt,

            CreatedAt = now,

            UpdatedAt = now
        };
    }

    public bool SynchronizeIdentity(
        string firstName,
        string lastName,
        string email,
        long tokenIssuedAt)
    {
        if (tokenIssuedAt <= LastIdentityTokenIssuedAt)
        {
            return false;
        }

        firstName = firstName.Trim();

        lastName = lastName.Trim();

        email = email.Trim();

        var identityChanged =
            FirstName != firstName ||
            LastName != lastName ||
            Email != email;

        FirstName = firstName;

        LastName = lastName;

        Email = email;

        LastIdentityTokenIssuedAt = tokenIssuedAt;

        if (identityChanged)
        {
            UpdatedAt = DateTimeOffset.UtcNow;
        }

        return true;
    }

    public void UpdatePhoneNumber(string? phoneNumber)
    {
        var normalizedPhoneNumber =
            string.IsNullOrWhiteSpace(phoneNumber)
                ? null
                : phoneNumber.Trim();

        if (PhoneNumber == normalizedPhoneNumber)
        {
            return;
        }

        PhoneNumber = normalizedPhoneNumber;

        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
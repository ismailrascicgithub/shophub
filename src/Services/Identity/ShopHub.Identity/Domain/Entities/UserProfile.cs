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

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static UserProfile Create(
        string keycloakUserId,
        string firstName,
        string lastName,
        string email)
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

            CreatedAt = now,

            UpdatedAt = now
        };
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
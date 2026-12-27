namespace ShopHub.Identity.Application.Features.Profile.Shared;

public sealed class ProfileValidationException(Dictionary<string, string[]> errors) : Exception
{
    public Dictionary<string, string[]> Errors { get; } = errors;
}

public sealed class ProfileClaimsException(string message) : Exception(message);

public sealed class ProfileConflictException(string message) : Exception(message);

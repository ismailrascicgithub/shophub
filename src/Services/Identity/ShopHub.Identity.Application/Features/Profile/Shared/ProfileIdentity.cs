namespace ShopHub.Identity.Application.Features.Profile.Shared;

public sealed record ProfileIdentity(
    string UserId,
    string FirstName,
    string LastName,
    string Email,
    long TokenIssuedAt);

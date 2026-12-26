using ShopHub.Identity.Application.Features.Profile.Shared;

namespace ShopHub.Identity.Application.Features.Profile.UpdateProfile;

public static class UpdateProfileValidator
{
    public static void Validate(
        UpdateProfileRequest request)
    {
        var errors =
            new Dictionary<string, string[]>();

        if (!string.IsNullOrWhiteSpace(
                request.PhoneNumber))
        {
            var phoneNumber =
                request.PhoneNumber.Trim();

            if (phoneNumber.Length > 30)
            {
                errors["phoneNumber"] =
                [
                    "Phone number must not exceed 30 characters."
                ];
            }
            else if (
                phoneNumber.Count(
                    character => char.IsAsciiDigit(character)) < 7 ||
                phoneNumber.Any(character =>
                    !char.IsAsciiDigit(character) &&
                    character is not ('+' or '-' or ' ' or '(' or ')')))
            {
                errors["phoneNumber"] =
                [
                    "Phone number has an invalid format."
                ];
            }
        }

        if (errors.Count > 0)
        {
            throw new ProfileValidationException(errors);
        }
    }
}

using ShopHub.Order.Application;
using ShopHub.Order.Domain.Enums;

namespace ShopHub.Order.Application.Features.Orders.CreateOrder;

public static class CreateOrderValidator
{
    public static void Validate(CreateOrderRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.ExpectedItems is not { Length: > 0 and <= 100 } items ||
            items.Any(i => i is null || i.ProductId == Guid.Empty || i.Quantity <= 0 || i.UnitPrice <= 0) ||
            items.Select(i => i.ProductId).Distinct().Count() != items.Length)
        {
            errors["expectedItems"] = ["Provide each displayed product, quantity and unit price once."];
        }

        if (request.CheckoutId == Guid.Empty)
        {
            errors["checkoutId"] =
                ["Checkout identifier is required."];
        }

        if (request.ShippingAddress is null)
        {
            errors["shippingAddress"] =
                ["Shipping address is required."];
        }
        else
        {
            var address = request.ShippingAddress;

            ValidateRequired(
                errors, "shippingAddress.fullName",
                address.FullName, 150);

            ValidateRequired(
                errors, "shippingAddress.street",
                address.Street, 250);

            ValidateRequired(
                errors, "shippingAddress.city",
                address.City, 100);

            ValidateRequired(
                errors, "shippingAddress.postalCode",
                address.PostalCode, 20);

            ValidateRequired(
                errors, "shippingAddress.country",
                address.Country, 100);

            ValidateRequired(
                errors, "shippingAddress.phoneNumber",
                address.PhoneNumber, 30);

            if (!string.IsNullOrWhiteSpace(address.PhoneNumber))
            {
                var phone = address.PhoneNumber;

                if (phone.Count(char.IsAsciiDigit) < 7 ||
                    phone.Any(character =>
                        !char.IsAsciiDigit(character) &&
                        character is not ('+' or '-' or ' '
                            or '(' or ')')))
                {
                    errors["shippingAddress.phoneNumber"] =
                        ["Phone number is invalid."];
                }
            }
        }

        if (!string.Equals(
                request.PaymentOutcome,
                nameof(PaymentOutcome.Success),
                StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(
                request.PaymentOutcome,
                nameof(PaymentOutcome.Failure),
                StringComparison.OrdinalIgnoreCase))
        {
            errors["paymentOutcome"] =
                ["Payment outcome must be Success or Failure."];
        }

        if (errors.Count > 0)
        {
            throw new OrderValidationException(errors);
        }
    }

    private static void ValidateRequired(
        Dictionary<string, string[]> errors,
        string propertyName,
        string? value,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[propertyName] = ["This field is required."];
            return;
        }

        if (value.Trim().Length > maximumLength)
        {
            errors[propertyName] =
                [$"Maximum length is {maximumLength} characters."];
        }
    }
}

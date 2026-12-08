namespace ShopHub.Order.Domain.ValueObjects;

public sealed class ShippingAddress
{
    private ShippingAddress()
    {
    }

    public ShippingAddress(
        string fullName,
        string street,
        string city,
        string postalCode,
        string country,
        string phoneNumber)
    {
        FullName = fullName.Trim();
        Street = street.Trim();
        City = city.Trim();
        PostalCode = postalCode.Trim();
        Country = country.Trim();
        PhoneNumber = phoneNumber.Trim();
    }

    public string FullName { get; private set; } = string.Empty;

    public string Street { get; private set; } = string.Empty;

    public string City { get; private set; } = string.Empty;

    public string PostalCode { get; private set; } = string.Empty;

    public string Country { get; private set; } = string.Empty;

    public string PhoneNumber { get; private set; } = string.Empty;
}
namespace ShopHub.Catalog.Validation;

internal static class ProductValidator
{
    public static Dictionary<string, string[]> Validate(
        Guid categoryId,
        string? name,
        string? description,
        string? sku,
        decimal price,
        string? imageUrl)
    {
        var errors = new Dictionary<string, string[]>();

        if (categoryId == Guid.Empty)
        {
            errors["categoryId"] =
                ["Category is required."];
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            errors["name"] =
                ["Product name is required."];
        }
        else if (name.Trim().Length > 200)
        {
            errors["name"] =
                ["Product name cannot exceed 200 characters."];
        }

        if (description?.Trim().Length > 4000)
        {
            errors["description"] =
                ["Description cannot exceed 4000 characters."];
        }

        if (string.IsNullOrWhiteSpace(sku))
        {
            errors["sku"] =
                ["SKU is required."];
        }
        else if (sku.Trim().Length > 50)
        {
            errors["sku"] =
                ["SKU cannot exceed 50 characters."];
        }

        if (price <= 0 ||
            price > 9999999999999999.99m)
        {
            errors["price"] =
                ["Price must be positive and within the supported range."];
        }
        else if (decimal.Round(price, 2) != price)
        {
            errors["price"] =
                ["Price cannot have more than two decimal places."];
        }

        if (!string.IsNullOrWhiteSpace(imageUrl))
        {
            var url = imageUrl.Trim();

            if (url.Length > 2048 ||
                !Uri.TryCreate(
                    url,
                    UriKind.Absolute,
                    out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp &&
                 uri.Scheme != Uri.UriSchemeHttps))
            {
                errors["imageUrl"] =
                    ["Image URL must be a valid HTTP or HTTPS URL."];
            }
        }

        return errors;
    }
}
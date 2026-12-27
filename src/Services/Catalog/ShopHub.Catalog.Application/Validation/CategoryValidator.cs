namespace ShopHub.Catalog.Application.Validation;

internal static class CategoryValidator
{
    public static Dictionary<string, string[]> Validate(
        string? name,
        string? description)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(name))
        {
            errors["name"] =
                ["Category name is required."];
        }
        else if (name.Trim().Length > 100)
        {
            errors["name"] =
                ["Category name cannot exceed 100 characters."];
        }

        if (description?.Trim().Length > 1000)
        {
            errors["description"] =
                ["Description cannot exceed 1000 characters."];
        }

        return errors;
    }
}
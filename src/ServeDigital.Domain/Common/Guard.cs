namespace ServeDigital.Domain.Common;

/// <summary>Shared validation for free-text domain fields.</summary>
public static class Guard
{
    /// <summary>Returns the trimmed value, or throws when it is empty or longer than <paramref name="max"/>.</summary>
    public static string Required(string value, string name, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{name} must not be empty.", name);
        var trimmed = value.Trim();
        if (trimmed.Length > max)
            throw new ArgumentException($"{name} must not exceed {max} characters.", name);
        return trimmed;
    }

    /// <summary>Returns the trimmed value or null when blank; throws when longer than <paramref name="max"/>.</summary>
    public static string? Optional(string? value, string name, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        if (trimmed.Length > max)
            throw new ArgumentException($"{name} must not exceed {max} characters.", name);
        return trimmed;
    }
}

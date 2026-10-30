namespace ServeDigital.Domain.Registry;

/// <summary>The levels above a class in the Classificação das Atividades Económicas de Timor-Leste.</summary>
public enum ClassificationLevel
{
    /// <summary>A letter, A to U.</summary>
    Section = 1,
    /// <summary>Two digits, e.g. 56.</summary>
    Division = 2,
    /// <summary>Three digits, e.g. 561.</summary>
    Group = 3,
}

/// <summary>
/// A section, division or group heading of the classification annexed to Decree-Law 83/2022. Headings
/// organise the selectable classes (<see cref="EconomicActivity"/>) the way the decree lists them:
/// A, 01, 011, 0111. They are reference data seeded by migration and never change at runtime.
/// </summary>
public sealed class ClassificationHeading
{
    public string Code { get; private set; } = string.Empty;
    public ClassificationLevel Level { get; private set; }
    /// <summary>The heading as published (Portuguese).</summary>
    public string Name { get; private set; } = string.Empty;
    /// <summary>The section of a division, or the division of a group; null for a section.</summary>
    public string? ParentCode { get; private set; }

    private ClassificationHeading() { } // EF Core

    public ClassificationHeading(string code, ClassificationLevel level, string name, string? parentCode)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Heading code must not be empty.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Heading name must not be empty.", nameof(name));
        if ((level == ClassificationLevel.Section) != (parentCode is null))
            throw new ArgumentException("Only sections have no parent heading.", nameof(parentCode));

        Code = code.Trim().ToUpperInvariant();
        Level = level;
        Name = name.Trim();
        ParentCode = parentCode?.Trim().ToUpperInvariant();
    }
}

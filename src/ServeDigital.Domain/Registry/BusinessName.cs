using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ServeDigital.Domain.Registry;

/// <summary>Rules for comparing business names when checking for duplicates and admissibility.</summary>
public static partial class BusinessName
{
    // Legal-form words that do not distinguish one business name from another.
    // Provisional list pending SERVE's confirmed naming rules.
    private static readonly HashSet<string> LegalFormWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "lda", "limitada", "unipessoal", "sa", "eni", "sociedade", "anonima", "ltd", "limited", "llc", "inc", "co", "company", "e", "and", "&",
    };

    /// <summary>Lower-cased name without punctuation, accents or legal-form words.</summary>
    public static string Distinctive(string name)
    {
        var withoutAccents = new string(name.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .ToArray());
        // Dots join abbreviations ("S.A." is "SA") rather than separate words
        var words = NonWord().Split(withoutAccents.Replace(".", string.Empty).ToLowerInvariant())
            .Where(w => w.Length > 0 && !LegalFormWords.Contains(w));
        return string.Join(' ', words);
    }

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex NonWord();
}

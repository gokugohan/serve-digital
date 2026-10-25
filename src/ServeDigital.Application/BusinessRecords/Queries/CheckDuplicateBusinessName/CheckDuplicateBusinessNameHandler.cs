using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.BusinessRecords.Queries.CheckDuplicateBusinessName;

/// <summary>
/// Finds existing businesses whose names may be confused with a proposed name (Doc 05 FR-011).
/// Results are alerts for an officer to review; nothing is merged or blocked.
/// </summary>
public sealed partial class CheckDuplicateBusinessNameHandler
{
    private const int MaxResults = 10;

    // Legal-form words that do not distinguish one business name from another.
    // Provisional list pending SERVE's confirmed naming rules.
    private static readonly HashSet<string> LegalFormWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "lda", "limitada", "unipessoal", "sa", "s.a", "sociedade", "anonima", "ltd", "limited", "llc", "inc", "co", "company", "e", "and", "&",
    };

    private readonly IApplicationDbContext _db;

    public CheckDuplicateBusinessNameHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<DuplicateBusinessRecordDto>> HandleAsync(
        CheckDuplicateBusinessNameQuery query,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.LegalName))
            return Array.Empty<DuplicateBusinessRecordDto>();

        var exact = query.LegalName.Trim().ToLower();
        var core = Distinctive(query.LegalName);

        // Too little distinctive text to compare safely: fall back to an exact match only
        var candidates = core.Length < 3
            ? _db.BusinessRecords.Where(b => b.LegalName.ToLower() == exact)
            : _db.BusinessRecords.Where(b =>
                b.LegalName.ToLower() == exact ||
                b.LegalName.ToLower().Contains(core) ||
                core.Contains(b.LegalName.ToLower()));

        var rows = await candidates
            .AsNoTracking()
            .OrderBy(b => b.LegalName)
            .Take(MaxResults * 5)
            .Select(b => new DuplicateBusinessRecordDto(
                b.Id,
                b.BusinessNumber,
                b.LegalName,
                b.BusinessType.ToString(),
                b.Status.ToString(),
                b.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        // Closest matches first: same distinctive name, then names that contain it
        return rows
            .OrderByDescending(r => Distinctive(r.LegalName) == core)
            .ThenBy(r => Math.Abs(r.LegalName.Length - query.LegalName.Trim().Length))
            .Take(MaxResults)
            .ToList();
    }

    /// <summary>Lower-cased name without punctuation, accents or legal-form words.</summary>
    internal static string Distinctive(string name)
    {
        var withoutAccents = new string(name.Normalize(NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .ToArray());
        var words = NonWord().Split(withoutAccents.ToLowerInvariant())
            .Where(w => w.Length > 0 && !LegalFormWords.Contains(w));
        return string.Join(' ', words);
    }

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex NonWord();
}

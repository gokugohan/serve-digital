using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Documents;

namespace ServeDigital.Application.Cases;

/// <summary>
/// SERVE only accepts a complete package: an application cannot be submitted, or found complete,
/// until its documents are on file, whichever channel it came through.
/// </summary>
public static partial class CaseDocumentRules
{
    public static async Task EnsureOnFileAsync(
        IApplicationDbContext db,
        RegistrationCase registrationCase,
        CancellationToken cancellationToken)
    {
        var onFile = await db.Documents
            .Where(d => d.CaseId == registrationCase.Id)
            .Select(d => d.DocumentType)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (registrationCase.CaseType == CaseType.NewRegistration)
        {
            var missing = DocumentRequirements.Missing(registrationCase.BusinessType, registrationCase.Applicant?.Capacity, onFile);
            if (missing.Count > 0)
                throw new InvalidOperationException(
                    $"Required documents are missing: {string.Join(", ", missing.Select(Describe))}.");
        }
        else if (onFile.Count == 0)
        {
            // Amendments, renewals and activity additions have no fixed checklist yet, but need supporting evidence
            throw new InvalidOperationException("Upload at least one supporting document first.");
        }
    }

    private static string Describe(DocumentType type) => WordBoundary().Replace(type.ToString(), " $1").ToLowerInvariant();

    [GeneratedRegex("(?<=[a-z])([A-Z])")]
    private static partial Regex WordBoundary();
}

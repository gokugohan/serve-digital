using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Documents;

namespace ServeDigital.Application.Cases.Queries.GetDocumentChecklist;

public sealed record GetDocumentChecklistQuery(Guid CaseId);

public sealed record DocumentChecklistItemDto(string DocumentType, string Level, int Provided);

/// <summary>
/// What SERVE expects for this application's legal form. <c>Applies</c> is false for amendments
/// and renewals, which have no fixed checklist yet.
/// </summary>
public sealed record DocumentChecklistDto(
    bool Applies,
    string BusinessType,
    IReadOnlyList<DocumentChecklistItemDto> Items,
    IReadOnlyList<string> MissingRequired);

public sealed class GetDocumentChecklistHandler
{
    private readonly IApplicationDbContext _db;

    public GetDocumentChecklistHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<DocumentChecklistDto?> HandleAsync(
        GetDocumentChecklistQuery query,
        CancellationToken cancellationToken = default)
    {
        var registrationCase = await _db.RegistrationCases
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == query.CaseId, cancellationToken);
        if (registrationCase is null) return null;

        if (registrationCase.CaseType != CaseType.NewRegistration)
            return new DocumentChecklistDto(false, registrationCase.BusinessType.ToString(), [], []);

        var provided = await _db.Documents
            .Where(d => d.CaseId == query.CaseId)
            .GroupBy(d => d.DocumentType)
            .Select(g => new { Type = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Type, x => x.Count, cancellationToken);

        var capacity = registrationCase.Applicant?.Capacity;
        var items = DocumentRequirements.For(registrationCase.BusinessType, capacity)
            .Select(r => new DocumentChecklistItemDto(
                r.DocumentType.ToString(),
                r.Level.ToString(),
                provided.GetValueOrDefault(r.DocumentType)))
            .ToList();
        var missing = DocumentRequirements.Missing(registrationCase.BusinessType, capacity, provided.Keys)
            .Select(t => t.ToString())
            .ToList();

        return new DocumentChecklistDto(true, registrationCase.BusinessType.ToString(), items, missing);
    }
}

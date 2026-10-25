using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Application.Authorization;

/// <summary>
/// Ownership rules for applicants (users without a staff role). Staff access is governed by
/// role policies; applicants may only act on their own cases, their own cases' documents,
/// and businesses created by their own approved registrations.
/// </summary>
public sealed class ApplicantAccess
{
    /// <summary>Statuses in which the applicant may change a case's content (details or documents).</summary>
    public static readonly CaseStatus[] EditableStatuses = [CaseStatus.Draft, CaseStatus.ReturnedForCorrection];

    private readonly IApplicationDbContext _db;

    public ApplicantAccess(IApplicationDbContext db)
    {
        _db = db;
    }

    public Task<bool> OwnsCaseAsync(Guid caseId, Guid userId, CancellationToken cancellationToken = default) =>
        _db.RegistrationCases.AnyAsync(c => c.Id == caseId && c.ApplicantId == userId, cancellationToken);

    /// <summary>True when the case is the applicant's and is open for applicant changes.</summary>
    public Task<bool> CanEditCaseAsync(Guid caseId, Guid userId, CancellationToken cancellationToken = default) =>
        _db.RegistrationCases.AnyAsync(
            c => c.Id == caseId && c.ApplicantId == userId && EditableStatuses.Contains(c.Status),
            cancellationToken);

    /// <summary>A business belongs to the applicant whose approved new-registration case created it.</summary>
    public IQueryable<Guid> OwnedBusinessIds(Guid userId) =>
        _db.RegistrationCases
            .Where(c => c.ApplicantId == userId &&
                        c.CaseType == CaseType.NewRegistration &&
                        (c.Status == CaseStatus.Approved || c.Status == CaseStatus.Closed) &&
                        c.BusinessRecordId != null)
            .Select(c => c.BusinessRecordId!.Value);

    public Task<bool> OwnsBusinessAsync(Guid businessRecordId, Guid userId, CancellationToken cancellationToken = default) =>
        OwnedBusinessIds(userId).AnyAsync(id => id == businessRecordId, cancellationToken);

    /// <summary>A document is visible to the applicant when it is attached to one of their cases.</summary>
    public Task<bool> CanViewDocumentAsync(Guid documentId, Guid userId, CancellationToken cancellationToken = default) =>
        _db.Documents.AnyAsync(
            d => d.Id == documentId &&
                 d.CaseId != null &&
                 _db.RegistrationCases.Any(c => c.Id == d.CaseId && c.ApplicantId == userId),
            cancellationToken);
}

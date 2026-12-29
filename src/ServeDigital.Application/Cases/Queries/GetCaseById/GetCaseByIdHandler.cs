using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Application.Cases;
using ServeDigital.Application.NameReservations;
using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Application.Cases.Queries.GetCaseById;

public sealed class GetCaseByIdHandler
{
    private readonly IApplicationDbContext _db;
    private readonly NameAvailability _names;

    public GetCaseByIdHandler(IApplicationDbContext db, NameAvailability names)
    {
        _db = db;
        _names = names;
    }

    public async Task<CaseDetailDto?> HandleAsync(
        GetCaseByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var registrationCase = await _db.RegistrationCases
            .AsNoTracking()
            .Include(c => c.StatusHistory)
            .Include(c => c.Assignments)
            .Include(c => c.CompletenessReviews)
            .Include(c => c.CorrectionRequests)
                .ThenInclude(r => r.Items)
            .Include(c => c.Reviews)
            .Include(c => c.Decisions)
            .FirstOrDefaultAsync(c => c.Id == query.Id, cancellationToken);

        if (registrationCase is null) return null;

        var certificate = await NameCertificateAsync(registrationCase, cancellationToken);

        return new CaseDetailDto(
            registrationCase.Id,
            registrationCase.CaseReference,
            registrationCase.CaseType.ToString(),
            registrationCase.Status.ToString(),
            registrationCase.LegalName,
            registrationCase.BusinessType.ToString(),
            registrationCase.ApplicantId,
            registrationCase.AssignedToUserId,
            registrationCase.BusinessRecordId,
            registrationCase.CreatedAtUtc,
            registrationCase.SubmittedAtUtc,
            registrationCase.UpdatedAtUtc,
            registrationCase.StatusHistory
                .OrderBy(s => s.ChangedAtUtc)
                .Select(s => new CaseStatusHistoryDto(
                    s.Id,
                    s.FromStatus.ToString(),
                    s.ToStatus.ToString(),
                    s.ChangedByUserId,
                    s.ChangedAtUtc,
                    s.Reason))
                .ToList(),
            registrationCase.Assignments
                .OrderBy(a => a.AssignedAtUtc)
                .Select(a => new CaseAssignmentDto(
                    a.Id,
                    a.AssignedToUserId,
                    a.AssignedByUserId,
                    a.AssignedAtUtc,
                    a.Notes))
                .ToList(),
            registrationCase.CompletenessReviews
                .OrderBy(r => r.ReviewedAtUtc)
                .Select(r => new CompletenessReviewDto(
                    r.Id,
                    r.ReviewerUserId,
                    r.ReviewedAtUtc,
                    r.Outcome.ToString(),
                    r.Notes))
                .ToList(),
            registrationCase.CorrectionRequests
                .OrderBy(r => r.RequestedAtUtc)
                .Select(r => new CorrectionRequestDto(
                    r.Id,
                    r.RequestedByUserId,
                    r.RequestedAtUtc,
                    r.Instructions,
                    r.Items.Select(i => new CorrectionItemDto(
                        i.Id,
                        i.FieldOrDocument,
                        i.Description,
                        i.Status.ToString()))
                    .ToList()))
                .ToList(),
            registrationCase.Reviews
                .OrderBy(r => r.ReviewedAtUtc)
                .Select(r => new ReviewRecordDto(
                    r.Id,
                    r.ReviewerUserId,
                    r.ReviewedAtUtc,
                    r.Findings,
                    r.Recommendation))
                .ToList(),
            registrationCase.Decisions
                .OrderBy(d => d.DecidedAtUtc)
                .Select(d => new DecisionRecordDto(
                    d.Id,
                    d.DecisionMakerUserId,
                    d.DecidedAtUtc,
                    d.Outcome.ToString(),
                    d.Reasons))
                .ToList(),
            registrationCase.IntakeChannel.ToString(),
            registrationCase.ToApplicationDto(),
            certificate,
            await _names.RequiresCertificateAsync(registrationCase, cancellationToken),
            registrationCase.ReceiptNumber,
            registrationCase.CollectionDueAtUtc,
            RegistrationCase.DeadlineState(
                registrationCase.Status,
                registrationCase.CollectionDueAtUtc,
                registrationCase.Decisions.Select(d => (DateTime?)d.DecidedAtUtc).Max(),
                DateTime.UtcNow),
            registrationCase.ChangeReason);
    }

    private async Task<NameCertificateDto?> NameCertificateAsync(RegistrationCase registrationCase, CancellationToken cancellationToken)
    {
        if (registrationCase.CaseType is not (CaseType.NewRegistration or CaseType.Amendment)) return null;

        var now = DateTime.UtcNow;
        var editable = registrationCase.Status is CaseStatus.Draft or CaseStatus.ReturnedForCorrection;
        var reservation = editable
            ? await _names.CertificateForAsync(registrationCase, now, cancellationToken)
            : await _db.NameReservations.AsNoTracking()
                .FirstOrDefaultAsync(r => r.CaseId == registrationCase.Id, cancellationToken);

        return reservation?.CertificateNumber is null
            ? null
            : new NameCertificateDto(reservation.CertificateNumber, reservation.Name, reservation.ExpiresAtUtc, reservation.StateAt(now));
    }
}

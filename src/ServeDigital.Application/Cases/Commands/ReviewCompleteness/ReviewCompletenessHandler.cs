using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Application.Cases.Commands.ReviewCompleteness;

public sealed class ReviewCompletenessHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public ReviewCompletenessHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task HandleAsync(
        ReviewCompletenessCommand command,
        CancellationToken cancellationToken = default)
    {
        var registrationCase = await _db.RegistrationCases
            .FirstOrDefaultAsync(c => c.Id == command.CaseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Registration case '{command.CaseId}' was not found.");

        // An application cannot be found complete without its documents, even one submitted before submission enforced them
        if (command.Outcome == CompletenessOutcome.Complete)
            await CaseDocumentRules.EnsureOnFileAsync(_db, registrationCase, cancellationToken);

        registrationCase.RecordCompletenessReview(command.Outcome, command.Notes, command.OfficerUserId);

        await _audit.RecordAsync(
            actionType: "Case.CompletenessReviewed",
            targetEntityType: "RegistrationCase",
            targetEntityId: registrationCase.Id.ToString(),
            actorUserId: command.OfficerUserId,
            detail: $"Completeness assessment recorded as '{command.Outcome}' for case '{registrationCase.CaseReference}'. Notes: {command.Notes}",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }
}

using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.Cases.Commands.RecordReview;

public sealed class RecordReviewHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public RecordReviewHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task HandleAsync(
        RecordReviewCommand command,
        CancellationToken cancellationToken = default)
    {
        var registrationCase = await _db.RegistrationCases
            .FirstOrDefaultAsync(c => c.Id == command.CaseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Registration case '{command.CaseId}' was not found.");

        registrationCase.RecordReview(command.Findings, command.Recommendation, command.OfficerUserId);

        await _audit.RecordAsync(
            actionType: "Case.ReviewRecorded",
            targetEntityType: "RegistrationCase",
            targetEntityId: registrationCase.Id.ToString(),
            actorUserId: command.OfficerUserId,
            detail: $"Substantive review recorded for case '{registrationCase.CaseReference}'. Recommendation: {command.Recommendation}",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }
}

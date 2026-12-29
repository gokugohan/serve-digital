using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.Cases.Commands.RequestCorrection;

public sealed class RequestCorrectionHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;
    private readonly ApplicantNotifier _notifier;

    public RequestCorrectionHandler(IApplicationDbContext db, IAuditService audit, ApplicantNotifier notifier)
    {
        _db = db;
        _audit = audit;
        _notifier = notifier;
    }

    public async Task HandleAsync(
        RequestCorrectionCommand command,
        CancellationToken cancellationToken = default)
    {
        var registrationCase = await _db.RegistrationCases
            .FirstOrDefaultAsync(c => c.Id == command.CaseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Registration case '{command.CaseId}' was not found.");

        var items = command.Items.Select(i => (i.FieldOrDocument, i.Description));
        registrationCase.RequestCorrection(command.Instructions, items, command.OfficerUserId);

        await _audit.RecordAsync(
            actionType: "Case.CorrectionRequested",
            targetEntityType: "RegistrationCase",
            targetEntityId: registrationCase.Id.ToString(),
            actorUserId: command.OfficerUserId,
            detail: $"Correction requested for case '{registrationCase.CaseReference}' ({command.Items.Count} items). Instructions: {command.Instructions}",
            cancellationToken: cancellationToken);

        await _notifier.ReturnedAsync(registrationCase, command.Instructions, command.OfficerUserId, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

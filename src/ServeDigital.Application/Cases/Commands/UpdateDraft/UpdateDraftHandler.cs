using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Cases.Commands.UpdateDraft;

public sealed record UpdateDraftCommand(
    Guid CaseId,
    string LegalName,
    BusinessType BusinessType,
    Guid ActorUserId);

public sealed class UpdateDraftHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public UpdateDraftHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task HandleAsync(
        UpdateDraftCommand command,
        CancellationToken cancellationToken = default)
    {
        var registrationCase = await _db.RegistrationCases
            .FirstOrDefaultAsync(c => c.Id == command.CaseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Registration case '{command.CaseId}' was not found.");

        registrationCase.UpdateDraft(command.LegalName, command.BusinessType, command.ActorUserId);

        await _audit.RecordAsync(
            actionType: "Case.DraftUpdated",
            targetEntityType: "RegistrationCase",
            targetEntityId: registrationCase.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"Draft '{registrationCase.CaseReference}' updated: name '{registrationCase.LegalName}', type {registrationCase.BusinessType}.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }
}

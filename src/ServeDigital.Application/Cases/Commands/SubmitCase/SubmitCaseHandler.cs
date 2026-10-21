using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.Cases.Commands.SubmitCase;

public sealed class SubmitCaseHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public SubmitCaseHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task HandleAsync(
        SubmitCaseCommand command,
        CancellationToken cancellationToken = default)
    {
        var registrationCase = await _db.RegistrationCases
            .FirstOrDefaultAsync(c => c.Id == command.CaseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Registration case '{command.CaseId}' was not found.");

        registrationCase.Submit(command.ActorUserId);

        await _audit.RecordAsync(
            actionType: "Case.Submitted",
            targetEntityType: "RegistrationCase",
            targetEntityId: registrationCase.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"Case '{registrationCase.CaseReference}' formally submitted.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }
}

using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;

namespace ServeDigital.Application.Cases.Commands.AssignCase;

public sealed class AssignCaseHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public AssignCaseHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task HandleAsync(
        AssignCaseCommand command,
        CancellationToken cancellationToken = default)
    {
        var registrationCase = await _db.RegistrationCases
            .FirstOrDefaultAsync(c => c.Id == command.CaseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Registration case '{command.CaseId}' was not found.");

        registrationCase.Assign(command.OfficerUserId, command.AssignedByUserId, command.Notes);

        await _audit.RecordAsync(
            actionType: "Case.Assigned",
            targetEntityType: "RegistrationCase",
            targetEntityId: registrationCase.Id.ToString(),
            actorUserId: command.AssignedByUserId,
            detail: $"Case '{registrationCase.CaseReference}' assigned to user '{command.OfficerUserId}'. Notes: {command.Notes}",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }
}

using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Cases.Commands.RecordDecision;

public sealed class RecordDecisionHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public RecordDecisionHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<RecordDecisionResult> HandleAsync(
        RecordDecisionCommand command,
        CancellationToken cancellationToken = default)
    {
        var registrationCase = await _db.RegistrationCases
            .FirstOrDefaultAsync(c => c.Id == command.CaseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Registration case '{command.CaseId}' was not found.");

        BusinessRecord? businessRecord = null;

        if (command.Outcome == DecisionOutcome.Approved)
        {
            // Transactionally create the BusinessRecord upon approval
            businessRecord = BusinessRecord.Create(
                registrationCase.LegalName,
                registrationCase.BusinessType,
                command.DecisionMakerUserId);

            // Assign a provisional official business number based on the case reference
            var businessNumber = "TL-" + registrationCase.CaseReference.Replace("CASE-", string.Empty);
            businessRecord.AssignBusinessNumber(businessNumber, command.DecisionMakerUserId);

            _db.BusinessRecords.Add(businessRecord);

            registrationCase.RecordDecision(
                command.Outcome,
                command.Reasons,
                command.DecisionMakerUserId,
                businessRecord.Id);

            await _audit.RecordAsync(
                actionType: "BusinessRecord.Created",
                targetEntityType: "BusinessRecord",
                targetEntityId: businessRecord.Id.ToString(),
                actorUserId: command.DecisionMakerUserId,
                detail: $"BusinessRecord '{businessRecord.LegalName}' created from approved case '{registrationCase.CaseReference}'.",
                cancellationToken: cancellationToken);
        }
        else
        {
            registrationCase.RecordDecision(
                command.Outcome,
                command.Reasons,
                command.DecisionMakerUserId);
        }

        await _audit.RecordAsync(
            actionType: "Case.DecisionRecorded",
            targetEntityType: "RegistrationCase",
            targetEntityId: registrationCase.Id.ToString(),
            actorUserId: command.DecisionMakerUserId,
            detail: $"Decision '{command.Outcome}' recorded for case '{registrationCase.CaseReference}'. Reasons: {command.Reasons}",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return new RecordDecisionResult(
            registrationCase.Id,
            command.Outcome,
            businessRecord?.Id,
            businessRecord?.BusinessNumber);
    }
}

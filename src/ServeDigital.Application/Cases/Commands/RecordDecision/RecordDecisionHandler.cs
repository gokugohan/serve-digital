using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Cases.Commands.RecordDecision;

public sealed class RecordDecisionHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;
    private readonly IBusinessNumberGenerator _numbers;

    public RecordDecisionHandler(IApplicationDbContext db, IAuditService audit, IBusinessNumberGenerator numbers)
    {
        _db = db;
        _audit = audit;
        _numbers = numbers;
    }

    public async Task<RecordDecisionResult> HandleAsync(
        RecordDecisionCommand command,
        CancellationToken cancellationToken = default)
    {
        // Reviews are needed for the separation-of-duties check in RecordDecision
        var registrationCase = await _db.RegistrationCases
            .Include(c => c.Reviews)
            .FirstOrDefaultAsync(c => c.Id == command.CaseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Registration case '{command.CaseId}' was not found.");

        BusinessRecord? businessRecord = null;

        if (command.Outcome == DecisionOutcome.Approved)
        {
            if (registrationCase.CaseType == CaseType.NewRegistration)
            {
                // Transactionally create the BusinessRecord upon approval
                businessRecord = BusinessRecord.Create(
                    registrationCase.LegalName,
                    registrationCase.BusinessType,
                    command.DecisionMakerUserId);

                businessRecord.AssignBusinessNumber(
                    await _numbers.NextAsync(cancellationToken),
                    command.DecisionMakerUserId);

                // Carry the approved application's details onto the new business record
                var approvedOn = DateTime.UtcNow;
                if (registrationCase.Address is not null)
                {
                    var a = registrationCase.Address;
                    businessRecord.SetRegisteredAddress(
                        new BusinessAddress(a.Municipality, a.AdministrativePost, a.Suco, a.StreetAddress),
                        command.DecisionMakerUserId,
                        $"From approved application {registrationCase.CaseReference}");
                }
                foreach (var activity in registrationCase.ProposedActivities.OrderByDescending(a => a.IsPrimary))
                {
                    businessRecord.AddActivity(
                        activity.EconomicActivityId,
                        activity.ActivityCode,
                        activity.Description,
                        activity.IsPrimary,
                        approvedOn,
                        command.DecisionMakerUserId);
                }
                if (registrationCase.ShareCapital is { } shareCapital)
                    businessRecord.SetShareCapital(shareCapital, command.DecisionMakerUserId,
                        $"From approved application {registrationCase.CaseReference}");
                if (registrationCase.BusinessParticulars is { } particulars)
                    businessRecord.SetParticulars(particulars.Origin, particulars.PhoneNumber, particulars.Email,
                        command.DecisionMakerUserId, $"From approved application {registrationCase.CaseReference}");
                foreach (var person in registrationCase.ProposedPeople)
                {
                    businessRecord.AddRepresentative(
                        person.FullName,
                        person.IdentificationNumber,
                        person.Role,
                        approvedOn,
                        null,
                        command.DecisionMakerUserId,
                        person.CapitalContribution,
                        new RepresentativeParticulars(
                            person.IdentificationType,
                            person.Nationality,
                            person.CivilStatus,
                            person.PersonalTaxIdentificationNumber,
                            person.PhoneNumber));
                }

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
            else if (registrationCase.CaseType == CaseType.Amendment)
            {
                if (!registrationCase.BusinessRecordId.HasValue)
                    throw new InvalidOperationException($"Amendment case '{registrationCase.Id}' is missing a linked BusinessRecordId.");

                businessRecord = await _db.BusinessRecords
                    .FirstOrDefaultAsync(b => b.Id == registrationCase.BusinessRecordId.Value, cancellationToken)
                    ?? throw new KeyNotFoundException($"Business record '{registrationCase.BusinessRecordId.Value}' was not found.");

                businessRecord.Update(
                    registrationCase.LegalName,
                    registrationCase.BusinessType,
                    command.DecisionMakerUserId,
                    registrationCase.ChangeReason);

                registrationCase.RecordDecision(
                    command.Outcome,
                    command.Reasons,
                    command.DecisionMakerUserId,
                    businessRecord.Id);

                await _audit.RecordAsync(
                    actionType: "BusinessRecord.Amended",
                    targetEntityType: "BusinessRecord",
                    targetEntityId: businessRecord.Id.ToString(),
                    actorUserId: command.DecisionMakerUserId,
                    detail: $"BusinessRecord '{businessRecord.LegalName}' amended from approved case '{registrationCase.CaseReference}'. Reason: {registrationCase.ChangeReason}",
                    cancellationToken: cancellationToken);
            }
            else if (registrationCase.CaseType == CaseType.Renewal)
            {
                if (!registrationCase.BusinessRecordId.HasValue)
                    throw new InvalidOperationException($"Renewal case '{registrationCase.Id}' is missing a linked BusinessRecordId.");

                businessRecord = await _db.BusinessRecords
                    .FirstOrDefaultAsync(b => b.Id == registrationCase.BusinessRecordId.Value, cancellationToken)
                    ?? throw new KeyNotFoundException($"Business record '{registrationCase.BusinessRecordId.Value}' was not found.");

                businessRecord.Renew(
                    renewalPeriodYears: 1,
                    actorUserId: command.DecisionMakerUserId,
                    notes: registrationCase.ChangeReason);

                registrationCase.RecordDecision(
                    command.Outcome,
                    command.Reasons,
                    command.DecisionMakerUserId,
                    businessRecord.Id);

                await _audit.RecordAsync(
                    actionType: "BusinessRecord.Renewed",
                    targetEntityType: "BusinessRecord",
                    targetEntityId: businessRecord.Id.ToString(),
                    actorUserId: command.DecisionMakerUserId,
                    detail: $"BusinessRecord '{businessRecord.LegalName}' renewed for 1 year from approved case '{registrationCase.CaseReference}'. Notes: {registrationCase.ChangeReason}",
                    cancellationToken: cancellationToken);
            }
            else if (registrationCase.CaseType == CaseType.ActivityAddition)
            {
                if (!registrationCase.BusinessRecordId.HasValue)
                    throw new InvalidOperationException($"Activity case '{registrationCase.Id}' is missing a linked BusinessRecordId.");

                businessRecord = await _db.BusinessRecords
                    .Include(b => b.Activities)
                    .Include(b => b.History)
                    .FirstOrDefaultAsync(b => b.Id == registrationCase.BusinessRecordId.Value, cancellationToken)
                    ?? throw new KeyNotFoundException($"Business record '{registrationCase.BusinessRecordId.Value}' was not found.");

                var approvedOn = DateTime.UtcNow;
                foreach (var activity in registrationCase.ProposedActivities.OrderBy(a => a.IsPrimary))
                {
                    _db.BusinessActivities.Add(businessRecord.AddActivity(
                        activity.EconomicActivityId,
                        activity.ActivityCode,
                        activity.Description,
                        activity.IsPrimary,
                        approvedOn,
                        command.DecisionMakerUserId));
                }

                registrationCase.RecordDecision(
                    command.Outcome,
                    command.Reasons,
                    command.DecisionMakerUserId,
                    businessRecord.Id);

                await _audit.RecordAsync(
                    actionType: "BusinessRecord.ActivitiesAdded",
                    targetEntityType: "BusinessRecord",
                    targetEntityId: businessRecord.Id.ToString(),
                    actorUserId: command.DecisionMakerUserId,
                    detail: $"Activities {string.Join(", ", registrationCase.ProposedActivities.Select(a => a.ActivityCode))} added from approved case '{registrationCase.CaseReference}'.",
                    cancellationToken: cancellationToken);
            }
            else
            {
                throw new NotSupportedException($"Unsupported case type '{registrationCase.CaseType}' for approval.");
            }
        }
        else
        {
            registrationCase.RecordDecision(
                command.Outcome,
                command.Reasons,
                command.DecisionMakerUserId);
        }

        if (registrationCase.CaseType == CaseType.NewRegistration)
        {
            var certificate = await _db.NameReservations.FirstOrDefaultAsync(
                r => r.CaseId == registrationCase.Id && r.ConsumedAtUtc == null, cancellationToken);
            if (command.Outcome == DecisionOutcome.Approved)
                certificate?.Consume(registrationCase.Id, DateTime.UtcNow);
            else
                certificate?.Release();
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

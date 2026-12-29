using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Activities;
using ServeDigital.Application.Cases.Commands.CreateCase;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Cases.Commands.CreateRegisterChangeCase;

/// <summary>Request to change a registered business's activities, owners or representatives.</summary>
public sealed record CreateRegisterChangeCaseCommand(
    Guid BusinessRecordId,
    IReadOnlyList<ActivityInput> AddActivities,
    IReadOnlyList<Guid> EndActivityIds,
    IReadOnlyList<PersonInput> AddPeople,
    IReadOnlyList<Guid> RemoveRepresentativeIds,
    string ChangeReason,
    Guid ApplicantId);

public sealed class CreateRegisterChangeCaseHandler
{
    private readonly IApplicationDbContext _db;
    private readonly ICaseReferenceGenerator _referenceGenerator;
    private readonly IAuditService _audit;
    private readonly ActivityCatalog _catalog;

    public CreateRegisterChangeCaseHandler(
        IApplicationDbContext db,
        ICaseReferenceGenerator referenceGenerator,
        IAuditService audit,
        ActivityCatalog catalog)
    {
        _db = db;
        _referenceGenerator = referenceGenerator;
        _audit = audit;
        _catalog = catalog;
    }

    public async Task<CreateCaseResult> HandleAsync(
        CreateRegisterChangeCaseCommand command,
        CancellationToken cancellationToken = default)
    {
        var record = await _db.BusinessRecords
            .Include(b => b.Activities)
            .Include(b => b.Representatives)
            .FirstOrDefaultAsync(b => b.Id == command.BusinessRecordId, cancellationToken)
            ?? throw new KeyNotFoundException($"Business record '{command.BusinessRecordId}' was not found.");

        // Draft: approved, but a mistake was found before the certificate was collected
        if (record.Status is not (BusinessStatus.Draft or BusinessStatus.Active or BusinessStatus.Suspended))
            throw new InvalidOperationException($"The register cannot be changed for a business in '{record.Status}' status.");

        var openCase = await _db.RegistrationCases.AnyAsync(
            c => c.BusinessRecordId == command.BusinessRecordId &&
                 c.Status != CaseStatus.Closed &&
                 c.Status != CaseStatus.Rejected &&
                 c.Status != CaseStatus.Approved,
            cancellationToken);
        if (openCase)
            throw new InvalidOperationException("This business already has an application in progress.");

        var activities = record.Activities.Where(a => a.IsActive).ToDictionary(a => a.Id);
        var people = record.Representatives.Where(r => r.IsActive).ToDictionary(r => r.Id);
        var removals = new List<ProposedRemoval>();
        foreach (var id in command.EndActivityIds.Distinct())
        {
            if (!activities.Remove(id, out var activity))
                throw new ArgumentException("An activity to end is not a current activity of this business.");
            removals.Add(new ProposedRemoval(RemovalKind.Activity, id, $"{activity.ActivityCode} — {activity.Description}"));
        }
        foreach (var id in command.RemoveRepresentativeIds.Distinct())
        {
            if (!people.Remove(id, out var person))
                throw new ArgumentException("A person to remove is not a current owner or representative of this business.");
            removals.Add(new ProposedRemoval(RemovalKind.Representative, id, $"{person.FullName} ({person.Role})"));
        }

        var added = await _catalog.ResolveAsync(command.AddActivities, cancellationToken);
        if (added.Select(a => a.EconomicActivityId).Distinct().Count() != added.Count)
            throw new ArgumentException("The same activity is listed twice.");
        // Against what remains, so an activity can be ended and re-entered as the primary one
        var remaining = activities.Values.Select(a => a.EconomicActivityId).ToHashSet();
        if (added.FirstOrDefault(a => remaining.Contains(a.EconomicActivityId)) is { } duplicate)
            throw new ArgumentException($"The business already carries out activity {duplicate.ActivityCode}.");

        if (command.EndActivityIds.Count > 0 && activities.Count + added.Count == 0)
            throw new ArgumentException("A registered business must keep at least one activity.");
        if (command.RemoveRepresentativeIds.Count > 0 && people.Count + command.AddPeople.Count == 0)
            throw new ArgumentException("A registered business must keep at least one owner or representative.");

        var reference = _referenceGenerator.GenerateReference();
        var registrationCase = RegistrationCase.CreateRegisterChange(
            record.Id,
            record.LegalName,
            record.BusinessType,
            added,
            command.AddPeople.Select(p => p.ToDomain()),
            removals,
            command.ApplicantId,
            reference,
            command.ChangeReason);

        _db.RegistrationCases.Add(registrationCase);

        await _audit.RecordAsync(
            actionType: "Case.RegisterChangeCreated",
            targetEntityType: "RegistrationCase",
            targetEntityId: registrationCase.Id.ToString(),
            actorUserId: command.ApplicantId,
            detail: $"CaseRef={reference}; BusinessRecordId={record.Id}; Removals={removals.Count}; " +
                    $"Activities={added.Count}; People={command.AddPeople.Count}; Reason={command.ChangeReason}",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return new CreateCaseResult(registrationCase.Id, registrationCase.CaseReference);
    }
}

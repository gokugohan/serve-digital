using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Activities;
using ServeDigital.Application.Cases.Commands.CreateCase;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Cases.Commands.CreateActivityAdditionCase;

/// <summary>Request to add catalog activities to a registered business (SERVE_F_1-14).</summary>
public sealed record CreateActivityAdditionCaseCommand(
    Guid BusinessRecordId,
    IReadOnlyList<ActivityInput> Activities,
    Guid ApplicantId,
    string? Notes = null);

public sealed class CreateActivityAdditionCaseHandler
{
    private readonly IApplicationDbContext _db;
    private readonly ICaseReferenceGenerator _referenceGenerator;
    private readonly IAuditService _audit;
    private readonly ActivityCatalog _catalog;

    public CreateActivityAdditionCaseHandler(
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
        CreateActivityAdditionCaseCommand command,
        CancellationToken cancellationToken = default)
    {
        var record = await _db.BusinessRecords
            .Include(b => b.Activities)
            .FirstOrDefaultAsync(b => b.Id == command.BusinessRecordId, cancellationToken)
            ?? throw new KeyNotFoundException($"Business record '{command.BusinessRecordId}' was not found.");

        if (record.Status != BusinessStatus.Active && record.Status != BusinessStatus.Suspended)
            throw new InvalidOperationException($"Activities cannot be added to a business in '{record.Status}' status.");

        var openCase = await _db.RegistrationCases.AnyAsync(
            c => c.BusinessRecordId == command.BusinessRecordId &&
                 c.Status != CaseStatus.Closed &&
                 c.Status != CaseStatus.Rejected &&
                 c.Status != CaseStatus.Approved,
            cancellationToken);
        if (openCase)
            throw new InvalidOperationException("This business already has an application in progress.");

        var activities = await _catalog.ResolveAsync(command.Activities, cancellationToken);
        var existing = record.Activities.Where(a => a.IsActive).Select(a => a.EconomicActivityId).ToHashSet();
        var duplicate = activities.FirstOrDefault(a => existing.Contains(a.EconomicActivityId));
        if (duplicate is not null)
            throw new ArgumentException($"The business already carries out activity {duplicate.ActivityCode}.");

        var reference = _referenceGenerator.GenerateReference();
        var registrationCase = RegistrationCase.CreateActivityAddition(
            record.Id,
            record.LegalName,
            record.BusinessType,
            activities,
            command.ApplicantId,
            reference,
            command.Notes);

        _db.RegistrationCases.Add(registrationCase);

        await _audit.RecordAsync(
            actionType: "Case.ActivityAdditionCreated",
            targetEntityType: "RegistrationCase",
            targetEntityId: registrationCase.Id.ToString(),
            actorUserId: command.ApplicantId,
            detail: $"CaseRef={reference}; BusinessRecordId={record.Id}; Activities={string.Join(", ", activities.Select(a => a.ActivityCode))}",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return new CreateCaseResult(registrationCase.Id, registrationCase.CaseReference);
    }
}

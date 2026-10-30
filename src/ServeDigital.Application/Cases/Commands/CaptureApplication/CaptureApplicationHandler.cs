using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Activities;
using ServeDigital.Application.Cases.Commands.CreateCase;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Cases.Commands.CaptureApplication;

/// <summary>An application captured by an officer for an applicant visiting a SERVE office.</summary>
public sealed record CaptureApplicationCommand(
    string LegalName,
    BusinessType BusinessType,
    ApplicantInput Applicant,
    AddressInput Address,
    IReadOnlyList<ActivityInput> Activities,
    IReadOnlyList<PersonInput> People,
    Guid OfficerUserId,
    decimal? ShareCapital = null,
    BusinessParticularsInput? Business = null);

public sealed record UpdateApplicationCommand(
    Guid CaseId,
    string LegalName,
    BusinessType BusinessType,
    ApplicantInput Applicant,
    AddressInput Address,
    IReadOnlyList<ActivityInput> Activities,
    IReadOnlyList<PersonInput> People,
    Guid ActorUserId,
    decimal? ShareCapital = null,
    BusinessParticularsInput? Business = null);

public sealed class CaptureApplicationHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;
    private readonly ICaseReferenceGenerator _referenceGenerator;
    private readonly ActivityCatalog _catalog;

    public CaptureApplicationHandler(
        IApplicationDbContext db,
        IAuditService audit,
        ICaseReferenceGenerator referenceGenerator,
        ActivityCatalog catalog)
    {
        _db = db;
        _audit = audit;
        _referenceGenerator = referenceGenerator;
        _catalog = catalog;
    }

    public async Task<CreateCaseResult> HandleAsync(
        CaptureApplicationCommand command,
        CancellationToken cancellationToken = default)
    {
        var caseReference = _referenceGenerator.GenerateReference();
        var activities = await _catalog.ResolveAsync(command.Activities, cancellationToken);

        var registrationCase = RegistrationCase.CreateAtCounter(
            command.LegalName,
            command.BusinessType,
            command.Applicant.ToDomain(),
            command.Address.ToDomain(),
            activities,
            command.People.Select(p => p.ToDomain()),
            command.OfficerUserId,
            caseReference,
            command.ShareCapital,
            command.Business?.ToDomain());

        _db.RegistrationCases.Add(registrationCase);

        await _audit.RecordAsync(
            actionType: "Case.Captured",
            targetEntityType: "RegistrationCase",
            targetEntityId: registrationCase.Id.ToString(),
            actorUserId: command.OfficerUserId,
            detail: $"Application '{caseReference}' for '{registrationCase.LegalName}' captured at SERVE office for applicant '{registrationCase.Applicant!.FullName}'.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return new CreateCaseResult(registrationCase.Id, registrationCase.CaseReference);
    }

    public async Task HandleAsync(
        UpdateApplicationCommand command,
        CancellationToken cancellationToken = default)
    {
        var registrationCase = await _db.RegistrationCases
            .FirstOrDefaultAsync(c => c.Id == command.CaseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Registration case '{command.CaseId}' was not found.");

        var activities = await _catalog.ResolveAsync(command.Activities, cancellationToken);

        registrationCase.UpdateApplication(
            command.LegalName,
            command.BusinessType,
            command.Applicant.ToDomain(),
            command.Address.ToDomain(),
            activities,
            command.People.Select(p => p.ToDomain()),
            command.ActorUserId,
            command.ShareCapital,
            command.Business?.ToDomain());

        await _audit.RecordAsync(
            actionType: "Case.ApplicationUpdated",
            targetEntityType: "RegistrationCase",
            targetEntityId: registrationCase.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"Application details for '{registrationCase.CaseReference}' updated.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }
}

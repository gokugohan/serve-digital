using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Application.Cases.Commands.CreateCase;

public sealed class CreateCaseHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;
    private readonly ICaseReferenceGenerator _referenceGenerator;

    public CreateCaseHandler(
        IApplicationDbContext db,
        IAuditService audit,
        ICaseReferenceGenerator referenceGenerator)
    {
        _db = db;
        _audit = audit;
        _referenceGenerator = referenceGenerator;
    }

    public async Task<CreateCaseResult> HandleAsync(
        CreateCaseCommand command,
        CancellationToken cancellationToken = default)
    {
        var caseReference = _referenceGenerator.GenerateReference();

        var registrationCase = RegistrationCase.Create(
            command.LegalName,
            command.BusinessType,
            command.ApplicantId,
            caseReference);

        _db.RegistrationCases.Add(registrationCase);

        await _audit.RecordAsync(
            actionType: "Case.Created",
            targetEntityType: "RegistrationCase",
            targetEntityId: registrationCase.Id.ToString(),
            actorUserId: command.ApplicantId,
            detail: $"Registration case created with reference '{caseReference}' for '{registrationCase.LegalName}'.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return new CreateCaseResult(registrationCase.Id, registrationCase.CaseReference);
    }
}

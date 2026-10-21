using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Cases.Commands.CreateCase;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Cases.Commands.CreateRenewalCase;

public sealed class CreateRenewalCaseHandler
{
    private readonly IApplicationDbContext _db;
    private readonly ICaseReferenceGenerator _referenceGenerator;
    private readonly IAuditService _auditService;

    public CreateRenewalCaseHandler(
        IApplicationDbContext db,
        ICaseReferenceGenerator referenceGenerator,
        IAuditService auditService)
    {
        _db = db;
        _referenceGenerator = referenceGenerator;
        _auditService = auditService;
    }

    public async Task<CreateCaseResult> HandleAsync(
        CreateRenewalCaseCommand command,
        CancellationToken cancellationToken = default)
    {
        var businessRecord = await _db.BusinessRecords
            .FirstOrDefaultAsync(b => b.Id == command.BusinessRecordId, cancellationToken)
            ?? throw new KeyNotFoundException($"Business record '{command.BusinessRecordId}' was not found.");

        if (businessRecord.Status != BusinessStatus.Active && businessRecord.Status != BusinessStatus.Suspended)
            throw new InvalidOperationException($"Cannot create a renewal case for a business in '{businessRecord.Status}' status.");

        // Check for active in-flight case on this record (Doc 07 Phase 7 Task 9: concurrency protection)
        var hasActiveCase = await _db.RegistrationCases
            .AnyAsync(c => c.BusinessRecordId == command.BusinessRecordId &&
                           c.Status != CaseStatus.Closed &&
                           c.Status != CaseStatus.Rejected &&
                           c.Status != CaseStatus.Approved,
                      cancellationToken);

        if (hasActiveCase)
            throw new InvalidOperationException($"An active case is already in progress for business record '{command.BusinessRecordId}'. Concurrent cases are not permitted.");

        var reference = _referenceGenerator.GenerateReference();

        var renewalCase = RegistrationCase.CreateRenewal(
            command.BusinessRecordId,
            businessRecord.LegalName,
            businessRecord.BusinessType,
            command.ApplicantId,
            reference,
            command.Notes);

        await _db.RegistrationCases.AddAsync(renewalCase, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            actionType: "Case.RenewalCreated",
            targetEntityType: "RegistrationCase",
            targetEntityId: renewalCase.Id.ToString(),
            actorUserId: command.ApplicantId,
            detail: $"CaseRef={reference}; BusinessRecordId={command.BusinessRecordId}; Notes={command.Notes}",
            cancellationToken: cancellationToken);

        return new CreateCaseResult(renewalCase.Id, renewalCase.CaseReference);
    }
}

using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Cases.Commands.CreateCase;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Cases.Commands.CreateAmendmentCase;

public sealed class CreateAmendmentCaseHandler
{
    private readonly IApplicationDbContext _db;
    private readonly ICaseReferenceGenerator _referenceGenerator;
    private readonly IAuditService _auditService;

    public CreateAmendmentCaseHandler(
        IApplicationDbContext db,
        ICaseReferenceGenerator referenceGenerator,
        IAuditService auditService)
    {
        _db = db;
        _referenceGenerator = referenceGenerator;
        _auditService = auditService;
    }

    public async Task<CreateCaseResult> HandleAsync(
        CreateAmendmentCaseCommand command,
        CancellationToken cancellationToken = default)
    {
        var businessRecord = await _db.BusinessRecords
            .FirstOrDefaultAsync(b => b.Id == command.BusinessRecordId, cancellationToken)
            ?? throw new KeyNotFoundException($"Business record '{command.BusinessRecordId}' was not found.");

        if (businessRecord.Status != BusinessStatus.Active && businessRecord.Status != BusinessStatus.Suspended)
            throw new InvalidOperationException($"Cannot create an amendment case for a business in '{businessRecord.Status}' status.");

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

        var amendmentCase = RegistrationCase.CreateAmendment(
            command.BusinessRecordId,
            command.ProposedLegalName,
            command.ProposedBusinessType,
            command.ApplicantId,
            reference,
            command.ChangeReason);

        await _db.RegistrationCases.AddAsync(amendmentCase, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            actionType: "Case.AmendmentCreated",
            targetEntityType: "RegistrationCase",
            targetEntityId: amendmentCase.Id.ToString(),
            actorUserId: command.ApplicantId,
            detail: $"CaseRef={reference}; BusinessRecordId={command.BusinessRecordId}; ProposedName={command.ProposedLegalName}; Reason={command.ChangeReason}",
            cancellationToken: cancellationToken);

        return new CreateCaseResult(amendmentCase.Id, amendmentCase.CaseReference);
    }
}

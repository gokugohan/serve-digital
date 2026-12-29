using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Cases.Commands.CreateCase;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Application.NameReservations;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Cases.Commands.CreateAmendmentCase;

public sealed class CreateAmendmentCaseHandler
{
    private readonly IApplicationDbContext _db;
    private readonly ICaseReferenceGenerator _referenceGenerator;
    private readonly IAuditService _auditService;
    private readonly NameAvailability _names;

    public CreateAmendmentCaseHandler(
        IApplicationDbContext db,
        ICaseReferenceGenerator referenceGenerator,
        IAuditService auditService,
        NameAvailability names)
    {
        _db = db;
        _referenceGenerator = referenceGenerator;
        _auditService = auditService;
        _names = names;
    }

    public async Task<CreateCaseResult> HandleAsync(
        CreateAmendmentCaseCommand command,
        CancellationToken cancellationToken = default)
    {
        var businessRecord = await _db.BusinessRecords
            .AsNoTracking()
            .Include(b => b.Representatives)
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

        var address = command.NewAddress?.ToDomain();
        var contributions = Contributions(command.NewContributions ?? [], businessRecord);
        var nothingNew =
            command.ProposedLegalName.Trim() == businessRecord.LegalName &&
            command.ProposedBusinessType == businessRecord.BusinessType &&
            (address is null || address.ToString() == businessRecord.RegisteredAddress?.ToString()) &&
            (command.NewShareCapital is null ||
             (command.NewShareCapital == businessRecord.ShareCapital &&
              businessRecord.Representatives.Where(r => r.IsActive).All(r =>
                  r.CapitalContribution == contributions.FirstOrDefault(c => c.RepresentativeId == r.Id)?.Amount)));
        if (nothingNew)
            throw new ArgumentException("Nothing is different from what the register already shows.");

        var reference = _referenceGenerator.GenerateReference();

        var amendmentCase = RegistrationCase.CreateAmendment(
            command.BusinessRecordId,
            command.ProposedLegalName,
            command.ProposedBusinessType,
            command.ApplicantId,
            reference,
            command.ChangeReason,
            address,
            command.NewShareCapital,
            contributions);

        // Refused here rather than on submission: an open application blocks every other change to the business
        if (await _names.RequiresCertificateAsync(amendmentCase, cancellationToken) &&
            await _names.CertificateForAsync(amendmentCase, DateTime.UtcNow, cancellationToken) is null)
            throw new InvalidOperationException(
                $"Changing the business name needs a valid name certificate (CAF) for \"{amendmentCase.LegalName}\". Reserve the name first.");

        await _db.RegistrationCases.AddAsync(amendmentCase, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            actionType: "Case.AmendmentCreated",
            targetEntityType: "RegistrationCase",
            targetEntityId: amendmentCase.Id.ToString(),
            actorUserId: command.ApplicantId,
            detail: $"CaseRef={reference}; BusinessRecordId={command.BusinessRecordId}; ProposedName={command.ProposedLegalName}; NewAddress={address}; NewShareCapital={command.NewShareCapital:N2}; Reason={command.ChangeReason}",
            cancellationToken: cancellationToken);

        return new CreateCaseResult(amendmentCase.Id, amendmentCase.CaseReference);
    }

    private static List<ProposedContribution> Contributions(IReadOnlyList<ContributionInput> inputs, BusinessRecord record)
    {
        if (inputs.Select(i => i.RepresentativeId).Distinct().Count() != inputs.Count)
            throw new ArgumentException("The same person is listed twice.");
        return inputs.Select(i =>
        {
            var person = record.Representatives.FirstOrDefault(r => r.Id == i.RepresentativeId && r.IsActive)
                ?? throw new ArgumentException("A person with a contribution is not a current owner or representative of this business.");
            return new ProposedContribution(person.Id, person.FullName, i.Amount);
        }).ToList();
    }
}

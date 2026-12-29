using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Application.NameReservations;
using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Application.Cases.Commands.SubmitCase;

public sealed class SubmitCaseHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;
    private readonly NameAvailability _names;
    private readonly IBusinessNumberGenerator _numbers;
    private readonly ApplicantNotifier _notifier;

    public SubmitCaseHandler(IApplicationDbContext db, IAuditService audit, NameAvailability names, IBusinessNumberGenerator numbers,
        ApplicantNotifier notifier)
    {
        _db = db;
        _audit = audit;
        _names = names;
        _numbers = numbers;
        _notifier = notifier;
    }

    public async Task HandleAsync(
        SubmitCaseCommand command,
        CancellationToken cancellationToken = default)
    {
        var registrationCase = await _db.RegistrationCases
            .FirstOrDefaultAsync(c => c.Id == command.CaseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Registration case '{command.CaseId}' was not found.");

        if (registrationCase.CaseType is CaseType.NewRegistration or CaseType.Amendment)
            await HoldNameCertificateAsync(registrationCase, cancellationToken);

        // SERVE only issues a receipt for a complete package
        await CaseDocumentRules.EnsureOnFileAsync(_db, registrationCase, cancellationToken);

        registrationCase.Submit(command.ActorUserId);
        registrationCase.IssueReceipt(
            registrationCase.ReceiptNumber ?? await _numbers.NextReceiptAsync(cancellationToken),
            registrationCase.SubmittedAtUtc!.Value);

        await _audit.RecordAsync(
            actionType: "Case.Submitted",
            targetEntityType: "RegistrationCase",
            targetEntityId: registrationCase.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"Case '{registrationCase.CaseReference}' formally submitted; receipt {registrationCase.ReceiptNumber}, collection due {registrationCase.CollectionDueAtUtc:yyyy-MM-dd}.",
            cancellationToken: cancellationToken);

        await _notifier.SubmittedAsync(registrationCase, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// A new registration must hold a valid Certificate of Admissibility (CAF) for its exact name, and so must a
    /// change of name unless that rule is switched off; a certificate that exists is held and used up either way.
    /// </summary>
    private async Task HoldNameCertificateAsync(RegistrationCase registrationCase, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var usesCertificate = registrationCase.CaseType == CaseType.NewRegistration ||
                              await _names.ChangesNameAsync(registrationCase, cancellationToken);
        var certificate = usesCertificate
            ? await _names.CertificateForAsync(registrationCase, now, cancellationToken)
            : null;
        if (certificate is null && await _names.RequiresCertificateAsync(registrationCase, cancellationToken))
            throw new InvalidOperationException(
                $"A valid name certificate (CAF) for \"{registrationCase.LegalName}\" is required before submitting. Reserve the name first.");

        // The name may have changed during correction; free any certificate held for the old name
        var stale = await _db.NameReservations
            .Where(r => r.CaseId == registrationCase.Id && r.ConsumedAtUtc == null)
            .ToListAsync(cancellationToken);
        stale.Where(r => r.Id != certificate?.Id).ToList().ForEach(r => r.Release());

        certificate?.HoldFor(registrationCase.Id, now);
    }
}

using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Application.NameReservations;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Documents;

namespace ServeDigital.Application.Cases.Commands.SubmitCase;

public sealed partial class SubmitCaseHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;
    private readonly NameAvailability _names;
    private readonly IBusinessNumberGenerator _numbers;

    public SubmitCaseHandler(IApplicationDbContext db, IAuditService audit, NameAvailability names, IBusinessNumberGenerator numbers)
    {
        _db = db;
        _audit = audit;
        _names = names;
        _numbers = numbers;
    }

    public async Task HandleAsync(
        SubmitCaseCommand command,
        CancellationToken cancellationToken = default)
    {
        var registrationCase = await _db.RegistrationCases
            .FirstOrDefaultAsync(c => c.Id == command.CaseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Registration case '{command.CaseId}' was not found.");

        if (registrationCase.CaseType == CaseType.NewRegistration)
            await HoldNameCertificateAsync(registrationCase, cancellationToken);

        // SERVE only issues a receipt for a complete package; at the counter the officer holds the documents
        if (registrationCase.IntakeChannel == IntakeChannel.Counter && registrationCase.CaseType == CaseType.NewRegistration)
        {
            var onFile = await _db.Documents
                .Where(d => d.CaseId == registrationCase.Id)
                .Select(d => d.DocumentType)
                .Distinct()
                .ToListAsync(cancellationToken);
            var missing = DocumentRequirements.Missing(registrationCase.BusinessType, registrationCase.Applicant?.Capacity, onFile);
            if (missing.Count > 0)
                throw new InvalidOperationException(
                    $"Required documents are missing: {string.Join(", ", missing.Select(Describe))}.");
        }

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

        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>A new registration must hold a valid Certificate of Admissibility (CAF) for its exact name.</summary>
    private async Task HoldNameCertificateAsync(RegistrationCase registrationCase, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var certificate = await _names.CertificateForAsync(registrationCase, now, cancellationToken)
            ?? throw new InvalidOperationException(
                $"A valid name certificate (CAF) for \"{registrationCase.LegalName}\" is required before submitting. Reserve the name first.");

        // The name may have changed during correction; free any certificate held for the old name
        var stale = await _db.NameReservations
            .Where(r => r.CaseId == registrationCase.Id && r.ConsumedAtUtc == null && r.Id != certificate.Id)
            .ToListAsync(cancellationToken);
        stale.ForEach(r => r.Release());

        certificate.HoldFor(registrationCase.Id, now);
    }

    private static string Describe(DocumentType type) => WordBoundary().Replace(type.ToString(), " $1").ToLowerInvariant();

    [GeneratedRegex("(?<=[a-z])([A-Z])")]
    private static partial Regex WordBoundary();
}

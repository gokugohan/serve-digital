using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Documents;

namespace ServeDigital.Application.Certificates;

public sealed class IssueFeeReceiptHandler
{
    private readonly IApplicationDbContext _db;
    private readonly ICertificateRenderer _renderer;
    private readonly IDocumentStorageService _storage;
    private readonly IAuditService _audit;
    private readonly IBusinessNumberGenerator _numbers;

    public IssueFeeReceiptHandler(
        IApplicationDbContext db,
        ICertificateRenderer renderer,
        IDocumentStorageService storage,
        IAuditService audit,
        IBusinessNumberGenerator numbers)
    {
        _db = db;
        _renderer = renderer;
        _storage = storage;
        _audit = audit;
        _numbers = numbers;
    }

    public async Task<IssuedFeeReceiptResult> HandleAsync(
        IssueFeeReceiptCommand command,
        CancellationToken cancellationToken = default)
    {
        var registrationCase = await _db.RegistrationCases
            .FirstOrDefaultAsync(c => c.Id == command.CaseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Application '{command.CaseId}' was not found.");

        if (registrationCase.Status == CaseStatus.Draft)
            throw new InvalidOperationException("A fee receipt cannot be issued for a draft application.");

        if (command.Lines.Count == 0)
            throw new InvalidOperationException("A fee receipt must have at least one line item.");

        var total = command.Lines.Sum(l => l.Amount);
        if (total <= 0)
            throw new InvalidOperationException("The total amount must be greater than zero.");

        string? businessNumber = null;
        string? tin = null;
        if (registrationCase.BusinessRecordId is { } recordId)
        {
            var record = await _db.BusinessRecords.AsNoTracking()
                .Where(b => b.Id == recordId)
                .Select(b => new { b.BusinessNumber, b.TaxIdentificationNumber })
                .FirstOrDefaultAsync(cancellationToken);
            businessNumber = record?.BusinessNumber;
            tin = record?.TaxIdentificationNumber;
        }

        var receiptNumber = await _numbers.NextReceiptAsync(cancellationToken);
        var now = DateTime.UtcNow;

        var data = new FeeReceiptData(
            ReceiptNumber: receiptNumber,
            ProcessNumber: registrationCase.CaseReference,
            BusinessNumber: businessNumber ?? "—",
            LegalName: registrationCase.LegalName,
            TaxIdentificationNumber: tin,
            PayerName: command.PayerName,
            Lines: command.Lines,
            TotalAmount: total,
            PaymentMethod: command.PaymentMethod,
            IssuedOnUtc: now);

        var pdf = _renderer.RenderFeeReceipt(data);
        var fileName = $"Recibo-{receiptNumber}-{now:yyyyMMdd-HHmmss}.pdf";

        using var stream = new MemoryStream(pdf);
        var stored = await _storage.SaveAsync(stream, fileName, cancellationToken);

        var document = Document.Create(
            $"Recibo de Emolumentos — {receiptNumber}",
            DocumentType.FeeReceipt,
            command.ActorUserId,
            caseId: registrationCase.Id,
            businessRecordId: registrationCase.BusinessRecordId,
            description: $"Fee receipt for {registrationCase.LegalName}.");
        document.AddVersion(fileName, "application/pdf", stored.FileSizeBytes, stored.StoragePath, stored.Sha256Checksum, command.ActorUserId);
        await _db.Documents.AddAsync(document, cancellationToken);

        await _audit.RecordAsync(
            actionType: "Receipt.FeeReceiptIssued",
            targetEntityType: "RegistrationCase",
            targetEntityId: registrationCase.Id.ToString(),
            actorUserId: command.ActorUserId,
            detail: $"Fee receipt {receiptNumber} issued for {total:N2} USD.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return new IssuedFeeReceiptResult(document.Id, fileName, receiptNumber);
    }
}

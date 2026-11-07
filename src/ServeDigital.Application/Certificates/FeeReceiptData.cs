namespace ServeDigital.Application.Certificates;

/// <summary>One line on the fee receipt: what was charged and how much.</summary>
public sealed record FeeLineItem(string Description, decimal Amount);

/// <summary>
/// Recibo de Emolumentos — the fee receipt SERVE, I.P. issues when collecting payment for a service.
/// Trilingual (Portuguese / Tetum / English), following the SERVE fee schedule from the published
/// emoluments table (DL 7/2017 and operating instructions).
/// </summary>
public sealed record FeeReceiptData(
    string ReceiptNumber,
    string ProcessNumber,
    string BusinessNumber,
    string LegalName,
    string? TaxIdentificationNumber,
    string PayerName,
    IReadOnlyList<FeeLineItem> Lines,
    decimal TotalAmount,
    string PaymentMethod,
    DateTime IssuedOnUtc);

public sealed record IssueFeeReceiptCommand(
    Guid CaseId,
    string PayerName,
    IReadOnlyList<FeeLineItem> Lines,
    string PaymentMethod,
    Guid ActorUserId);

public sealed record IssuedFeeReceiptResult(Guid DocumentId, string FileName, string ReceiptNumber);

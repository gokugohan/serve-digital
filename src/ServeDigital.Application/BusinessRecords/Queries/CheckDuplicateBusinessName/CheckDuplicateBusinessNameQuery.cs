namespace ServeDigital.Application.BusinessRecords.Queries.CheckDuplicateBusinessName;

public sealed record CheckDuplicateBusinessNameQuery(string LegalName);

public sealed record DuplicateBusinessRecordDto(
    Guid Id,
    string? BusinessNumber,
    string LegalName,
    string BusinessType,
    string Status,
    DateTime CreatedAtUtc);

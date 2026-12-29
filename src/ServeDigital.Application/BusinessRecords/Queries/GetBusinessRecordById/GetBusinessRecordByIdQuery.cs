using ServeDigital.Application.Cases;
namespace ServeDigital.Application.BusinessRecords.Queries.GetBusinessRecordById;

public sealed record GetBusinessRecordByIdQuery(Guid Id);

public sealed record BusinessRecordHistoryDto(
    Guid Id,
    Guid BusinessRecordId,
    string FieldName,
    string? OldValue,
    string? NewValue,
    Guid ChangedByUserId,
    DateTime ChangedAtUtc,
    string? ChangeReason);

public sealed record BusinessRecordDetailDto(
    Guid Id,
    string? BusinessNumber,
    string LegalName,
    string BusinessType,
    string Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    Guid? CreatedByUserId,
    Guid? UpdatedByUserId,
    IReadOnlyList<BusinessRecordHistoryDto> History,
    DateTime? ExpirationDateUtc = null,
    DateTime? LastRenewedAtUtc = null,
    AddressDto? RegisteredAddress = null,
    DateTime? CommencementDeclaredAtUtc = null,
    string? CommencementDeclaredBy = null,
    decimal? ShareCapital = null,
    string? TaxIdentificationNumber = null,
    string? Origin = null,
    string? ContactPhone = null,
    string? ContactEmail = null,
    // Whether staff may still edit these on the record; otherwise a register-change application is needed
    bool ActivitiesEditable = false,
    bool PeopleEditable = false);

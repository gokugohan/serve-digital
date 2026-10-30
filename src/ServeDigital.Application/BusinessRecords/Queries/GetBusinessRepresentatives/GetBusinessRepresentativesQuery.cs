namespace ServeDigital.Application.BusinessRecords.Queries.GetBusinessRepresentatives;

public sealed record GetBusinessRepresentativesQuery(Guid BusinessRecordId, bool? OnlyActive = null);

public sealed record BusinessRepresentativeDto(
    Guid Id,
    Guid BusinessRecordId,
    string FullName,
    string IdentificationNumber,
    string Role,
    bool IsActive,
    DateTime AppointedDate,
    DateTime? RevokedDate,
    string? Notes,
    decimal? CapitalContribution,
    string? IdentificationType = null,
    string? Nationality = null,
    string? CivilStatus = null,
    string? PersonalTaxIdentificationNumber = null,
    string? PhoneNumber = null);

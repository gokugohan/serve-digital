using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.BusinessRecords.Commands.AddBusinessRepresentative;

public sealed record AddBusinessRepresentativeCommand(
    Guid BusinessRecordId,
    string FullName,
    string IdentificationNumber,
    string Role,
    DateTime AppointedDate,
    string? Notes,
    Guid ActorUserId,
    decimal? CapitalContribution = null,
    RepresentativeParticulars? Particulars = null);

public sealed record AddBusinessRepresentativeResult(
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

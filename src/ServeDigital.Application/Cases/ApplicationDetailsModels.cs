using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Cases;

// Inputs and outputs for the captured application (applicant, address, activities, people).

public sealed record ApplicantInput(
    string FullName,
    string IdentificationType,
    string IdentificationNumber,
    string? PhoneNumber,
    string? Email,
    ApplicantCapacity Capacity);

public sealed record AddressInput(
    string Municipality,
    string? AdministrativePost,
    string? Suco,
    string StreetAddress);

/// <summary>An activity selected from the catalog (<see cref="ServeDigital.Domain.Registry.EconomicActivity"/>).</summary>
public sealed record ActivityInput(Guid EconomicActivityId, bool IsPrimary);

public sealed record PersonInput(
    string FullName,
    string IdentificationNumber,
    string Role,
    string? Nationality,
    decimal? CapitalContribution = null);

public sealed record ApplicantDto(
    string FullName,
    string IdentificationType,
    string IdentificationNumber,
    string? PhoneNumber,
    string? Email,
    string Capacity);

public sealed record AddressDto(string Municipality, string? AdministrativePost, string? Suco, string StreetAddress);

public sealed record ProposedActivityDto(Guid Id, Guid EconomicActivityId, string ActivityCode, string Description, bool IsPrimary);

public sealed record ProposedPersonDto(
    Guid Id,
    string FullName,
    string IdentificationNumber,
    string Role,
    string? Nationality,
    decimal? CapitalContribution);

/// <summary>The captured application; <c>Missing</c> lists what still blocks submission.</summary>
public sealed record ApplicationDetailsDto(
    ApplicantDto? Applicant,
    AddressDto? Address,
    IReadOnlyList<ProposedActivityDto> Activities,
    IReadOnlyList<ProposedPersonDto> People,
    IReadOnlyList<string> Missing,
    decimal? ShareCapital);

public static class ApplicationDetailsMapping
{
    public static ApplicantDetails ToDomain(this ApplicantInput a) =>
        new(a.FullName, a.IdentificationType, a.IdentificationNumber, a.PhoneNumber, a.Email, a.Capacity);

    public static BusinessAddress ToDomain(this AddressInput a) =>
        new(a.Municipality, a.AdministrativePost, a.Suco, a.StreetAddress);

    public static ProposedPerson ToDomain(this PersonInput p) =>
        new(p.FullName, p.IdentificationNumber, p.Role, p.Nationality, p.CapitalContribution);

    public static AddressDto? ToDto(this BusinessAddress? a) =>
        a is null ? null : new AddressDto(a.Municipality, a.AdministrativePost, a.Suco, a.StreetAddress);

    public static ApplicationDetailsDto ToApplicationDto(this RegistrationCase c) => new(
        c.Applicant is null
            ? null
            : new ApplicantDto(
                c.Applicant.FullName,
                c.Applicant.IdentificationType,
                c.Applicant.IdentificationNumber,
                c.Applicant.PhoneNumber,
                c.Applicant.Email,
                c.Applicant.Capacity.ToString()),
        c.Address.ToDto(),
        c.ProposedActivities
            .OrderByDescending(a => a.IsPrimary)
            .Select(a => new ProposedActivityDto(a.Id, a.EconomicActivityId, a.ActivityCode, a.Description, a.IsPrimary))
            .ToList(),
        c.ProposedPeople
            .Select(p => new ProposedPersonDto(p.Id, p.FullName, p.IdentificationNumber, p.Role, p.Nationality, p.CapitalContribution))
            .ToList(),
        c.IntakeChannel == IntakeChannel.Counter && c.CaseType == CaseType.NewRegistration
            ? c.MissingApplicationDetails()
            : [],
        c.ShareCapital);
}

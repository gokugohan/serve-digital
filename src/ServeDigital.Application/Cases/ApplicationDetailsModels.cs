using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Cases;

// Inputs and outputs for the captured application (applicant, address, activities, people), following
// SERVE's form SERVE_F_1-3.

public sealed record ApplicantInput(
    string FullName,
    string IdentificationType,
    string IdentificationNumber,
    string? PhoneNumber,
    string? Email,
    ApplicantCapacity Capacity,
    string? Nationality = null,
    DateOnly? DateOfBirth = null,
    string? ResidentialAddress = null,
    CommunicationLanguage? PreferredLanguage = null);

public sealed record AddressInput(
    string Municipality,
    string? AdministrativePost,
    string? Suco,
    string StreetAddress);

public sealed record BusinessParticularsInput(
    BusinessOrigin Origin,
    string? PhoneNumber = null,
    string? Email = null,
    string? ObjectClauseArticle = null,
    string? ExistingTaxIdentificationNumber = null);

/// <summary>An activity selected from the catalog (<see cref="ServeDigital.Domain.Registry.EconomicActivity"/>).</summary>
public sealed record ActivityInput(Guid EconomicActivityId, bool IsPrimary);

public sealed record PersonInput(
    string FullName,
    string IdentificationNumber,
    string Role,
    string? Nationality,
    decimal? CapitalContribution = null,
    string? IdentificationType = null,
    CivilStatus? CivilStatus = null,
    string? PersonalTaxIdentificationNumber = null,
    string? PhoneNumber = null);

public sealed record ApplicantDto(
    string FullName,
    string IdentificationType,
    string IdentificationNumber,
    string? PhoneNumber,
    string? Email,
    string Capacity,
    string? Nationality,
    DateOnly? DateOfBirth,
    string? ResidentialAddress,
    string? PreferredLanguage);

public sealed record AddressDto(string Municipality, string? AdministrativePost, string? Suco, string StreetAddress);

public sealed record BusinessParticularsDto(
    string Origin,
    string? PhoneNumber,
    string? Email,
    string? ObjectClauseArticle,
    string? ExistingTaxIdentificationNumber);

public sealed record ProposedActivityDto(Guid Id, Guid EconomicActivityId, string ActivityCode, string Description, bool IsPrimary);

public sealed record ProposedPersonDto(
    Guid Id,
    string FullName,
    string IdentificationNumber,
    string Role,
    string? Nationality,
    decimal? CapitalContribution,
    string? IdentificationType,
    string? CivilStatus,
    string? PersonalTaxIdentificationNumber,
    string? PhoneNumber);

/// <summary>An activity to end or a representative to remove (<c>Kind</c>: Activity or Representative).</summary>
public sealed record ProposedRemovalDto(Guid Id, string Kind, Guid TargetId, string Description);

/// <summary>The part of the new share capital one of the business's current people will hold.</summary>
public sealed record ContributionInput(Guid RepresentativeId, decimal Amount);

public sealed record ProposedContributionDto(Guid RepresentativeId, string FullName, decimal Amount);

/// <summary>The captured application; <c>Missing</c> lists what still blocks submission.</summary>
public sealed record ApplicationDetailsDto(
    ApplicantDto? Applicant,
    AddressDto? Address,
    IReadOnlyList<ProposedActivityDto> Activities,
    IReadOnlyList<ProposedPersonDto> People,
    IReadOnlyList<string> Missing,
    decimal? ShareCapital,
    BusinessParticularsDto? Business,
    IReadOnlyList<ProposedRemovalDto> Removals,
    IReadOnlyList<ProposedContributionDto> Contributions);

public static class ApplicationDetailsMapping
{
    public static ApplicantDetails ToDomain(this ApplicantInput a) =>
        new(a.FullName, a.IdentificationType, a.IdentificationNumber, a.PhoneNumber, a.Email, a.Capacity,
            a.Nationality, a.DateOfBirth, a.ResidentialAddress, a.PreferredLanguage);

    public static BusinessAddress ToDomain(this AddressInput a) =>
        new(a.Municipality, a.AdministrativePost, a.Suco, a.StreetAddress);

    public static BusinessParticulars ToDomain(this BusinessParticularsInput b) =>
        new(b.Origin, b.PhoneNumber, b.Email, b.ObjectClauseArticle, b.ExistingTaxIdentificationNumber);

    public static ProposedPerson ToDomain(this PersonInput p) =>
        new(p.FullName, p.IdentificationNumber, p.Role, p.Nationality, p.CapitalContribution,
            p.IdentificationType, p.CivilStatus, p.PersonalTaxIdentificationNumber, p.PhoneNumber);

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
                c.Applicant.Capacity.ToString(),
                c.Applicant.Nationality,
                c.Applicant.DateOfBirth,
                c.Applicant.ResidentialAddress,
                c.Applicant.PreferredLanguage?.ToString()),
        c.Address.ToDto(),
        c.ProposedActivities
            .OrderByDescending(a => a.IsPrimary)
            .Select(a => new ProposedActivityDto(a.Id, a.EconomicActivityId, a.ActivityCode, a.Description, a.IsPrimary))
            .ToList(),
        c.ProposedPeople
            .Select(p => new ProposedPersonDto(
                p.Id, p.FullName, p.IdentificationNumber, p.Role, p.Nationality, p.CapitalContribution,
                p.IdentificationType, p.CivilStatus?.ToString(), p.PersonalTaxIdentificationNumber, p.PhoneNumber))
            .ToList(),
        c.CaseType == CaseType.NewRegistration && c.Status is not (CaseStatus.Approved or CaseStatus.Rejected or CaseStatus.Closed)
            ? c.MissingApplicationDetails()
            : [],
        c.ShareCapital,
        c.BusinessParticulars is not { } b
            ? null
            : new BusinessParticularsDto(
                b.Origin.ToString(), b.PhoneNumber, b.Email, b.ObjectClauseArticle, b.ExistingTaxIdentificationNumber),
        c.ProposedRemovals
            .OrderBy(r => r.Kind).ThenBy(r => r.Description, StringComparer.Ordinal)
            .Select(r => new ProposedRemovalDto(r.Id, r.Kind.ToString(), r.TargetId, r.Description))
            .ToList(),
        c.ProposedContributions
            .OrderByDescending(p => p.Amount).ThenBy(p => p.FullName, StringComparer.Ordinal)
            .Select(p => new ProposedContributionDto(p.RepresentativeId, p.FullName, p.Amount))
            .ToList());
}

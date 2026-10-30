using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Certificates;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Application.Cases.Queries.GetApplicationForm;

public sealed record GetApplicationFormQuery(Guid CaseId);

/// <summary>A person listed on page 2 of SERVE_F_1-3. Codes (ID type, civil status) are left for the renderer to word.</summary>
public sealed record ApplicationFormPerson(
    string FullName,
    string IdentificationNumber,
    string? IdentificationType,
    string? CivilStatus,
    string? PersonalTaxIdentificationNumber,
    string? PhoneNumber,
    decimal? Contribution,
    decimal? SharePercent);

/// <summary>
/// SERVE_F_1-3 "Pedidu Rejistu no Lisensiamentu Komersiál", filled in from a captured application, for the
/// applicant to check and sign. Anything not captured is printed as a blank line to complete by hand.
/// </summary>
public sealed record ApplicationFormData(
    string ProcessNumber,
    ApplicantDetails? Applicant,
    string LegalName,
    string LegalForm,
    string? Seat,
    BusinessParticulars? Business,
    decimal? ShareCapital,
    IReadOnlyList<CertificateActivity> Activities,
    IReadOnlyList<ApplicationFormPerson> Shareholders,
    IReadOnlyList<ApplicationFormPerson> Administrators,
    IReadOnlyList<ApplicationFormPerson> FiscalCouncil,
    IReadOnlyList<ApplicationFormPerson> Secretaries);

public sealed record ApplicationFormFile(byte[] Content, string FileName);

public sealed class GetApplicationFormHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IApplicationFormRenderer _renderer;

    public GetApplicationFormHandler(IApplicationDbContext db, IApplicationFormRenderer renderer)
    {
        _db = db;
        _renderer = renderer;
    }

    public async Task<ApplicationFormFile> HandleAsync(GetApplicationFormQuery query, CancellationToken cancellationToken = default)
    {
        var c = await _db.RegistrationCases.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == query.CaseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Registration case '{query.CaseId}' was not found.");
        if (c.CaseType != CaseType.NewRegistration)
            throw new InvalidOperationException("The SERVE_F_1-3 application form is only for new registrations.");

        ApplicationFormPerson Person(ProposedPerson p) => new(
            p.FullName,
            p.IdentificationNumber,
            p.IdentificationType,
            p.CivilStatus?.ToString(),
            p.PersonalTaxIdentificationNumber,
            p.PhoneNumber,
            p.CapitalContribution,
            p.CapitalContribution is { } amount && c.ShareCapital is > 0 ? Math.Round(amount / c.ShareCapital.Value * 100, 2) : null);
        bool HasRole(ProposedPerson p, params string[] roles) => roles.Contains(p.Role, StringComparer.OrdinalIgnoreCase);
        List<ApplicationFormPerson> WithRoles(params string[] roles) =>
            c.ProposedPeople.Where(p => HasRole(p, roles)).Select(Person).ToList();

        var data = new ApplicationFormData(
            c.CaseReference,
            c.Applicant,
            c.LegalName,
            CertificateText.LegalForm(c.BusinessType),
            c.Address is { } a
                ? string.Join(", ", new[] { a.StreetAddress, a.Suco, a.AdministrativePost, a.Municipality }.Where(v => !string.IsNullOrWhiteSpace(v)))
                : null,
            c.BusinessParticulars,
            c.ShareCapital,
            c.ProposedActivities.OrderByDescending(x => x.IsPrimary).ThenBy(x => x.ActivityCode)
                .Select(x => new CertificateActivity(x.ActivityCode, x.Description)).ToList(),
            // As on the certificate: anyone holding capital, and owners/partners even before amounts are known
            c.ProposedPeople.Where(p => p.CapitalContribution is > 0 || HasRole(p, "Owner", "Partner", "Shareholder"))
                .OrderByDescending(p => p.CapitalContribution ?? 0).Select(Person).ToList(),
            WithRoles("Director", "Manager", "LegalRepresentative"),
            WithRoles("FiscalCouncilMember"),
            WithRoles("Secretary"));

        return new ApplicationFormFile(_renderer.RenderApplicationForm(data), $"SERVE_F_1-3_{c.CaseReference}.pdf");
    }
}

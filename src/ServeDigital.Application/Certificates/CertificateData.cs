using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Certificates;

public sealed record CertificateActivity(string Code, string Name);

/// <summary>A person named on a certificate: shareholder, administrator, representative, fiscal or secretary.</summary>
/// <remarks><c>IdentificationType</c> is already the Portuguese label (see <see cref="CertificateText.IdDocument"/>).</remarks>
public sealed record CertificatePerson(
    string FullName,
    string IdentificationNumber,
    decimal? Contribution,
    decimal? SharePercent,
    string? IdentificationType = null,
    string? PersonalTaxIdentificationNumber = null);

/// <summary>
/// Certidão do Registo Comercial. Sole traders get the ENIN layout (owner, ID number, address);
/// companies get the Sociedades Comerciais layout (seat, share capital, shareholders and officers).
/// </summary>
public sealed record RegistrationCertificateData(
    string ProcessNumber,
    string BusinessNumber,
    string LegalName,
    BusinessType BusinessType,
    string? Address,
    DateTime RegisteredOnUtc,
    string? TaxIdentificationNumber,
    decimal? ShareCapital,
    IReadOnlyList<CertificateActivity> Activities,
    CertificatePerson? Owner,
    IReadOnlyList<CertificatePerson> Shareholders,
    IReadOnlyList<CertificatePerson> Administrators,
    IReadOnlyList<CertificatePerson> LegalRepresentatives,
    IReadOnlyList<CertificatePerson> FiscalCouncil,
    IReadOnlyList<CertificatePerson> Secretaries,
    DateTime IssuedOnUtc,
    DateTime? ValidUntilUtc,
    string? ObjectClauseArticle = null)
{
    public bool IsSoleTrader => BusinessType == BusinessType.SoleTrader;
}

/// <summary>Averbamento: an approved change recorded against the registration.</summary>
public sealed record EndorsementData(
    int Number,
    string BusinessNumber,
    string LegalName,
    DateTime DateUtc,
    string Text,
    string ProcessNumber);

/// <summary>Autorização para Exercício de Atividade Económica (Decree-Law 34/2017).</summary>
public sealed record ActivityAuthorizationData(
    ActivityRiskLevel RiskLevel,
    string BusinessNumber,
    string LegalName,
    string? TaxIdentificationNumber,
    string? Address,
    IReadOnlyList<CertificateActivity> Activities,
    DateTime IssuedOnUtc);

/// <summary>A certificate the platform issued and archived as a document.</summary>
public sealed record IssuedCertificateResult(Guid DocumentId, string FileName);

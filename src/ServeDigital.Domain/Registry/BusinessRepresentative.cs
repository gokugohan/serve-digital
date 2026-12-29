using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.Registry;

/// <summary>
/// Authorized business representative, director, or power of attorney holder (Doc 05 FR-028, Doc 06 §7.1).
/// </summary>
public sealed class BusinessRepresentative : Entity
{
    public Guid BusinessRecordId { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string IdentificationNumber { get; private set; } = string.Empty;
    public string Role { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public DateTime AppointedDate { get; private set; }
    public DateTime? RevokedDate { get; private set; }
    public string? Notes { get; private set; }
    /// <summary>Share capital this person holds in the business (quota or shares), when they are an owner.</summary>
    public decimal? CapitalContribution { get; private set; }
    public string? IdentificationType { get; private set; }
    public string? Nationality { get; private set; }
    public CivilStatus? CivilStatus { get; private set; }
    /// <summary>The person's own TIN ("TIN Individuál" on SERVE_F_1-3).</summary>
    public string? PersonalTaxIdentificationNumber { get; private set; }
    public string? PhoneNumber { get; private set; }

    private BusinessRepresentative() { } // EF Core

    public BusinessRepresentative(
        Guid businessRecordId,
        string fullName,
        string identificationNumber,
        string role,
        DateTime appointedDate,
        string? notes = null,
        decimal? capitalContribution = null,
        RepresentativeParticulars? particulars = null)
    {
        if (capitalContribution <= 0)
            throw new ArgumentException("A capital contribution must be greater than zero.", nameof(capitalContribution));

        if (businessRecordId == Guid.Empty)
            throw new ArgumentException("Business record ID must not be empty.", nameof(businessRecordId));

        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Representative full name must not be empty.", nameof(fullName));

        var trimmedName = fullName.Trim();
        if (trimmedName.Length > 200)
            throw new ArgumentException("Representative full name must not exceed 200 characters.", nameof(fullName));

        if (string.IsNullOrWhiteSpace(identificationNumber))
            throw new ArgumentException("Identification number must not be empty.", nameof(identificationNumber));

        var trimmedId = identificationNumber.Trim();
        if (trimmedId.Length > 50)
            throw new ArgumentException("Identification number must not exceed 50 characters.", nameof(identificationNumber));

        if (string.IsNullOrWhiteSpace(role))
            throw new ArgumentException("Role must not be empty.", nameof(role));

        var trimmedRole = role.Trim();
        if (trimmedRole.Length > 100)
            throw new ArgumentException("Role must not exceed 100 characters.", nameof(role));

        Id = Guid.NewGuid();
        BusinessRecordId = businessRecordId;
        FullName = trimmedName;
        IdentificationNumber = trimmedId;
        Role = trimmedRole;
        IsActive = true;
        AppointedDate = appointedDate;
        Notes = notes?.Trim();
        CapitalContribution = capitalContribution;
        if (particulars is not null)
        {
            IdentificationType = Guard.Optional(particulars.IdentificationType, nameof(particulars.IdentificationType), 50);
            Nationality = Guard.Optional(particulars.Nationality, nameof(particulars.Nationality), 100);
            CivilStatus = Particulars.Civil(particulars.CivilStatus, nameof(particulars.CivilStatus));
            PersonalTaxIdentificationNumber = Guard.Optional(
                particulars.PersonalTaxIdentificationNumber, nameof(particulars.PersonalTaxIdentificationNumber), 50);
            PhoneNumber = Guard.Optional(particulars.PhoneNumber, nameof(particulars.PhoneNumber), 50);
        }
    }

    /// <summary>Set through <see cref="BusinessRecord.ChangeCapital"/>, which keeps everyone's parts consistent.</summary>
    internal void SetCapitalContribution(decimal? amount) => CapitalContribution = amount;

    public void Revoke(DateTime revokedDate, string? reason = null)
    {
        if (revokedDate < AppointedDate)
            throw new ArgumentException("Revocation date cannot be earlier than appointment date.", nameof(revokedDate));

        IsActive = false;
        RevokedDate = revokedDate;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            Notes = string.IsNullOrWhiteSpace(Notes)
                ? $"Revocation reason: {reason.Trim()}"
                : $"{Notes}; Revocation reason: {reason.Trim()}";
        }
    }
}

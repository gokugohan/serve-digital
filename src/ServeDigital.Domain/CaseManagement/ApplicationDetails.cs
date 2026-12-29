using ServeDigital.Domain.Common;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Domain.CaseManagement;

// Information captured for a new-registration application (Doc 05 §7 step 2:
// "capture applicant and proposed business information"). These are provisional data
// structures; field lists and reference values require validation with SERVE.

/// <summary>How an application reached SERVE.</summary>
public enum IntakeChannel
{
    /// <summary>Applicant applied through the online portal.</summary>
    Online = 1,

    /// <summary>Applicant came to a SERVE office and an officer captured the application.</summary>
    Counter = 2,
}

/// <summary>The capacity in which the applicant acts for the business.</summary>
public enum ApplicantCapacity
{
    Owner = 1,
    Director = 2,
    LegalRepresentative = 3,
    AuthorisedAgent = 4,
}

/// <summary>The person applying (who may not have a SERVE account), as on page 1 of SERVE_F_1-3.</summary>
public sealed class ApplicantDetails
{
    public string FullName { get; private set; } = string.Empty;
    public string IdentificationType { get; private set; } = string.Empty;
    public string IdentificationNumber { get; private set; } = string.Empty;
    public string? PhoneNumber { get; private set; }
    public string? Email { get; private set; }
    public ApplicantCapacity Capacity { get; private set; }
    public string? Nationality { get; private set; }
    public DateOnly? DateOfBirth { get; private set; }
    /// <summary>Where the applicant lives ("Hela Fatin").</summary>
    public string? ResidentialAddress { get; private set; }
    public CommunicationLanguage? PreferredLanguage { get; private set; }

    private ApplicantDetails() { } // EF Core

    public ApplicantDetails(
        string fullName,
        string identificationType,
        string identificationNumber,
        string? phoneNumber,
        string? email,
        ApplicantCapacity capacity,
        string? nationality = null,
        DateOnly? dateOfBirth = null,
        string? residentialAddress = null,
        CommunicationLanguage? preferredLanguage = null)
    {
        FullName = Guard.Required(fullName, nameof(fullName), 200);
        IdentificationType = Guard.Required(identificationType, nameof(identificationType), 50);
        IdentificationNumber = Guard.Required(identificationNumber, nameof(identificationNumber), 50);
        PhoneNumber = Guard.Optional(phoneNumber, nameof(phoneNumber), 50);
        Email = Guard.Optional(email, nameof(email), 256);
        if (!Enum.IsDefined(capacity))
            throw new ArgumentException("Applicant capacity is not valid.", nameof(capacity));
        Capacity = capacity;
        Nationality = Guard.Optional(nationality, nameof(nationality), 100);
        DateOfBirth = Particulars.BirthDate(dateOfBirth, nameof(dateOfBirth));
        ResidentialAddress = Guard.Optional(residentialAddress, nameof(residentialAddress), 300);
        if (preferredLanguage is { } language && !Enum.IsDefined(language))
            throw new ArgumentException("Preferred language is not valid.", nameof(preferredLanguage));
        PreferredLanguage = preferredLanguage;

        if (PhoneNumber is null && Email is null)
            throw new ArgumentException("Provide a phone number or an email address so SERVE can contact the applicant.");
    }
}

/// <summary>The business's own particulars from page 2 of SERVE_F_1-3 ("Dadus ba Rejistu").</summary>
public sealed class BusinessParticulars
{
    public BusinessOrigin Origin { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? Email { get; private set; }
    /// <summary>The article of the statutes that sets out the company's object ("Objetu Sosiál"), e.g. "3".</summary>
    public string? ObjectClauseArticle { get; private set; }
    /// <summary>NIF/TIN the business already holds, when it has traded before registering.</summary>
    public string? ExistingTaxIdentificationNumber { get; private set; }

    private BusinessParticulars() { } // EF Core

    public BusinessParticulars(
        BusinessOrigin origin,
        string? phoneNumber = null,
        string? email = null,
        string? objectClauseArticle = null,
        string? existingTaxIdentificationNumber = null)
    {
        if (!Enum.IsDefined(origin))
            throw new ArgumentException("Business origin is not valid.", nameof(origin));
        Origin = origin;
        PhoneNumber = Guard.Optional(phoneNumber, nameof(phoneNumber), 50);
        Email = Guard.Optional(email, nameof(email), 256);
        ObjectClauseArticle = Guard.Optional(objectClauseArticle, nameof(objectClauseArticle), 20);
        ExistingTaxIdentificationNumber = Guard.Optional(existingTaxIdentificationNumber, nameof(existingTaxIdentificationNumber), 50);
    }
}

/// <summary>An economic activity the business intends to carry out.</summary>
public sealed class ProposedActivity
{
    public Guid Id { get; private set; }
    public Guid EconomicActivityId { get; private set; }
    public string ActivityCode { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public bool IsPrimary { get; private set; }

    private ProposedActivity() { } // EF Core

    /// <summary>
    /// Creates a proposed activity from a catalog <see cref="Registry.EconomicActivity"/>. The
    /// code and description are copied at the time of selection, which keeps the captured
    /// application stable even if the catalog entry is later edited.
    /// </summary>
    public ProposedActivity(Guid economicActivityId, string activityCode, string description, bool isPrimary)
    {
        if (economicActivityId == Guid.Empty)
            throw new ArgumentException("An economic activity must be selected.", nameof(economicActivityId));

        Id = Guid.NewGuid();
        EconomicActivityId = economicActivityId;
        ActivityCode = Guard.Required(activityCode, nameof(activityCode), 20);
        Description = Guard.Required(description, nameof(description), 500);
        IsPrimary = isPrimary;
    }
}

/// <summary>What a <see cref="ProposedRemoval"/> takes off the register.</summary>
public enum RemovalKind
{
    Activity = 1,
    Representative = 2,
}

/// <summary>An activity to end, or a representative to remove, when a register change is approved.</summary>
public sealed class ProposedRemoval
{
    public Guid Id { get; private set; }
    public RemovalKind Kind { get; private set; }
    /// <summary>The BusinessActivity or BusinessRepresentative to end.</summary>
    public Guid TargetId { get; private set; }
    /// <summary>What it was called when requested, so the application stays readable.</summary>
    public string Description { get; private set; } = string.Empty;

    private ProposedRemoval() { } // EF Core

    public ProposedRemoval(RemovalKind kind, Guid targetId, string description)
    {
        if (targetId == Guid.Empty)
            throw new ArgumentException("Select what to remove.", nameof(targetId));

        Id = Guid.NewGuid();
        Kind = kind;
        TargetId = targetId;
        Description = Guard.Required(description, nameof(description), 600);
    }
}

/// <summary>The part of a new share capital one of the business's current people will hold.</summary>
public sealed class ProposedContribution
{
    public Guid Id { get; private set; }
    public Guid RepresentativeId { get; private set; }
    /// <summary>The person's name when requested, so the application stays readable.</summary>
    public string FullName { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }

    private ProposedContribution() { } // EF Core

    public ProposedContribution(Guid representativeId, string fullName, decimal amount)
    {
        if (representativeId == Guid.Empty)
            throw new ArgumentException("Select who holds the capital.", nameof(representativeId));
        if (amount <= 0)
            throw new ArgumentException("A capital contribution must be greater than zero.", nameof(amount));

        Id = Guid.NewGuid();
        RepresentativeId = representativeId;
        FullName = Guard.Required(fullName, nameof(fullName), 200);
        Amount = amount;
    }
}

/// <summary>An owner, partner, director or representative named in the application.</summary>
public sealed class ProposedPerson
{
    public Guid Id { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string IdentificationNumber { get; private set; } = string.Empty;
    public string Role { get; private set; } = string.Empty;
    public string? Nationality { get; private set; }
    /// <summary>Amount of share capital this person contributes (their quota or shares); null for non-owners.</summary>
    public decimal? CapitalContribution { get; private set; }
    public string? IdentificationType { get; private set; }
    public CivilStatus? CivilStatus { get; private set; }
    /// <summary>The person's own TIN ("TIN Individuál").</summary>
    public string? PersonalTaxIdentificationNumber { get; private set; }
    public string? PhoneNumber { get; private set; }

    private ProposedPerson() { } // EF Core

    public ProposedPerson(
        string fullName,
        string identificationNumber,
        string role,
        string? nationality,
        decimal? capitalContribution = null,
        string? identificationType = null,
        CivilStatus? civilStatus = null,
        string? personalTaxIdentificationNumber = null,
        string? phoneNumber = null)
    {
        if (capitalContribution <= 0)
            throw new ArgumentException("A capital contribution must be greater than zero.", nameof(capitalContribution));

        Id = Guid.NewGuid();
        FullName = Guard.Required(fullName, nameof(fullName), 200);
        IdentificationNumber = Guard.Required(identificationNumber, nameof(identificationNumber), 50);
        Role = Guard.Required(role, nameof(role), 100);
        Nationality = Guard.Optional(nationality, nameof(nationality), 100);
        CapitalContribution = capitalContribution;
        IdentificationType = Guard.Optional(identificationType, nameof(identificationType), 50);
        CivilStatus = Particulars.Civil(civilStatus, nameof(civilStatus));
        PersonalTaxIdentificationNumber = Guard.Optional(personalTaxIdentificationNumber, nameof(personalTaxIdentificationNumber), 50);
        PhoneNumber = Guard.Optional(phoneNumber, nameof(phoneNumber), 50);
    }
}

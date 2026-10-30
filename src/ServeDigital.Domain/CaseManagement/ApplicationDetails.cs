using ServeDigital.Domain.Common;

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

/// <summary>The person applying (who may not have a SERVE account).</summary>
public sealed class ApplicantDetails
{
    public string FullName { get; private set; } = string.Empty;
    public string IdentificationType { get; private set; } = string.Empty;
    public string IdentificationNumber { get; private set; } = string.Empty;
    public string? PhoneNumber { get; private set; }
    public string? Email { get; private set; }
    public ApplicantCapacity Capacity { get; private set; }

    private ApplicantDetails() { } // EF Core

    public ApplicantDetails(
        string fullName,
        string identificationType,
        string identificationNumber,
        string? phoneNumber,
        string? email,
        ApplicantCapacity capacity)
    {
        FullName = Guard.Required(fullName, nameof(fullName), 200);
        IdentificationType = Guard.Required(identificationType, nameof(identificationType), 50);
        IdentificationNumber = Guard.Required(identificationNumber, nameof(identificationNumber), 50);
        PhoneNumber = Guard.Optional(phoneNumber, nameof(phoneNumber), 50);
        Email = Guard.Optional(email, nameof(email), 256);
        if (!Enum.IsDefined(capacity))
            throw new ArgumentException("Applicant capacity is not valid.", nameof(capacity));
        Capacity = capacity;

        if (PhoneNumber is null && Email is null)
            throw new ArgumentException("Provide a phone number or an email address so SERVE can contact the applicant.");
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

    private ProposedPerson() { } // EF Core

    public ProposedPerson(
        string fullName,
        string identificationNumber,
        string role,
        string? nationality,
        decimal? capitalContribution = null)
    {
        if (capitalContribution <= 0)
            throw new ArgumentException("A capital contribution must be greater than zero.", nameof(capitalContribution));

        Id = Guid.NewGuid();
        FullName = Guard.Required(fullName, nameof(fullName), 200);
        IdentificationNumber = Guard.Required(identificationNumber, nameof(identificationNumber), 50);
        Role = Guard.Required(role, nameof(role), 100);
        Nationality = Guard.Optional(nationality, nameof(nationality), 100);
        CapitalContribution = capitalContribution;
    }
}

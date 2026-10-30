using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Domain.Documents;

public enum RequirementLevel
{
    /// <summary>Must be on file before a counter application can be submitted.</summary>
    Required = 1,

    /// <summary>Needed only in some circumstances (e.g. foreign owner, married owner); never blocks submission.</summary>
    IfApplicable = 2,
}

public sealed record DocumentRequirement(DocumentType DocumentType, RequirementLevel Level);

/// <summary>
/// Documents SERVE, I.P. asks for with a new registration, by legal form (SERVE_F_1-3 checklists,
/// Timor-Leste Trade Portal procedure 18). Provisional until confirmed with SERVE.
/// </summary>
public static class DocumentRequirements
{
    private const RequirementLevel R = RequirementLevel.Required;
    private const RequirementLevel O = RequirementLevel.IfApplicable;

    public static IReadOnlyList<DocumentRequirement> For(BusinessType businessType, ApplicantCapacity? capacity = null)
    {
        List<DocumentRequirement> list = businessType switch
        {
            BusinessType.SoleTrader =>
            [
                new(DocumentType.RegistrationForm, R),
                new(DocumentType.Identification, R),
                new(DocumentType.ProofOfAddress, R),
                new(DocumentType.MaritalStatus, R),
                new(DocumentType.TaxIdentification, R),
                new(DocumentType.ShareCapital, R),
                new(DocumentType.ProofOfResidence, O),
            ],
            BusinessType.SingleShareholderCompany or BusinessType.LimitedLiabilityCompany or BusinessType.JointStockCompany =>
            [
                new(DocumentType.RegistrationForm, R),
                new(DocumentType.ArticlesOfAssociation, R),
                new(DocumentType.Identification, R),
                new(DocumentType.ProofOfResidence, R),
                new(DocumentType.ProofOfAddress, R),
                new(DocumentType.ShareCapital, R),
                new(DocumentType.MaritalStatus, O),
            ],
            BusinessType.ForeignBranch =>
            [
                new(DocumentType.RegistrationForm, R),
                new(DocumentType.ForeignIncorporation, R),
                new(DocumentType.ArticlesOfAssociation, R),
                new(DocumentType.BoardResolution, R),
                new(DocumentType.Identification, R),
                new(DocumentType.ProofOfAddress, R),
            ],
            BusinessType.StateOwnedEnterprise =>
            [
                new(DocumentType.RegistrationForm, R),
                new(DocumentType.ArticlesOfAssociation, R),
                new(DocumentType.Identification, R),
                new(DocumentType.ProofOfResidence, R),
                new(DocumentType.ProofOfAddress, R),
            ],
            _ => [new(DocumentType.RegistrationForm, R)],
        };

        // An agent acting for the business must show their authority
        list.Add(new(DocumentType.PowerOfAttorney, capacity == ApplicantCapacity.AuthorisedAgent ? R : O));
        return list;
    }

    /// <summary>Required document types not among <paramref name="provided"/>.</summary>
    public static IReadOnlyList<DocumentType> Missing(
        BusinessType businessType,
        ApplicantCapacity? capacity,
        IEnumerable<DocumentType> provided)
    {
        var have = provided.ToHashSet();
        return For(businessType, capacity)
            .Where(r => r.Level == RequirementLevel.Required && !have.Contains(r.DocumentType))
            .Select(r => r.DocumentType)
            .ToList();
    }
}

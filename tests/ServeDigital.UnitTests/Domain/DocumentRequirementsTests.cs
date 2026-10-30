using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Documents;
using ServeDigital.Domain.Registry;

namespace ServeDigital.UnitTests.Domain;

public class DocumentRequirementsTests
{
    [Theory]
    [InlineData(BusinessType.SoleTrader)]
    [InlineData(BusinessType.SingleShareholderCompany)]
    [InlineData(BusinessType.LimitedLiabilityCompany)]
    [InlineData(BusinessType.JointStockCompany)]
    [InlineData(BusinessType.ForeignBranch)]
    [InlineData(BusinessType.StateOwnedEnterprise)]
    public void EveryLegalForm_RequiresTheRegistrationFormAndIdentification(BusinessType type)
    {
        var required = Required(type);

        Assert.Contains(DocumentType.RegistrationForm, required);
        Assert.Contains(DocumentType.Identification, required);
        Assert.Contains(DocumentType.ProofOfAddress, required);
    }

    [Fact]
    public void SoleTrader_NeedsPersonalDocuments_NotArticles()
    {
        var required = Required(BusinessType.SoleTrader);

        Assert.Contains(DocumentType.MaritalStatus, required);
        Assert.Contains(DocumentType.TaxIdentification, required);
        Assert.DoesNotContain(DocumentType.ArticlesOfAssociation, required);
    }

    [Fact]
    public void LimitedCompany_NeedsArticlesCapitalAndResidentAdministrator()
    {
        var required = Required(BusinessType.LimitedLiabilityCompany);

        Assert.Contains(DocumentType.ArticlesOfAssociation, required);
        Assert.Contains(DocumentType.ShareCapital, required);
        Assert.Contains(DocumentType.ProofOfResidence, required);
    }

    [Fact]
    public void ForeignBranch_NeedsParentCompanyEvidence()
    {
        var required = Required(BusinessType.ForeignBranch);

        Assert.Contains(DocumentType.ForeignIncorporation, required);
        Assert.Contains(DocumentType.BoardResolution, required);
    }

    [Fact]
    public void PowerOfAttorney_IsRequiredOnlyForAnAuthorisedAgent()
    {
        Assert.DoesNotContain(DocumentType.PowerOfAttorney, Required(BusinessType.SoleTrader, ApplicantCapacity.Owner));
        Assert.Contains(DocumentType.PowerOfAttorney, Required(BusinessType.SoleTrader, ApplicantCapacity.AuthorisedAgent));
    }

    [Fact]
    public void Missing_ListsOnlyRequiredDocumentsNotOnFile()
    {
        var onFile = Required(BusinessType.LimitedLiabilityCompany).Where(t => t != DocumentType.ShareCapital);

        var missing = DocumentRequirements.Missing(BusinessType.LimitedLiabilityCompany, ApplicantCapacity.Owner, onFile);

        Assert.Equal([DocumentType.ShareCapital], missing);
    }

    private static List<DocumentType> Required(BusinessType type, ApplicantCapacity capacity = ApplicantCapacity.Owner) =>
        DocumentRequirements.For(type, capacity)
            .Where(r => r.Level == RequirementLevel.Required)
            .Select(r => r.DocumentType)
            .ToList();
}

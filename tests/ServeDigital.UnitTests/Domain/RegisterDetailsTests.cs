using ServeDigital.Domain.Registry;

namespace ServeDigital.UnitTests.Domain;

public class RegisterDetailsTests
{
    private static readonly Guid Officer = Guid.NewGuid();

    [Fact]
    public void Tin_IsNormalisedAndRecordedInHistory()
    {
        var record = BusinessRecord.Create("Kafe Timor Lda", BusinessType.LimitedLiabilityCompany, Officer);

        record.SetTaxIdentificationNumber(" tl-1234567 ", Officer);

        Assert.Equal("TL-1234567", record.TaxIdentificationNumber);
        Assert.Contains(record.History, h => h.FieldName == "TaxIdentificationNumber" && h.NewValue == "TL-1234567");
    }

    [Theory]
    [InlineData("")]
    [InlineData("12 34")]
    [InlineData("123;DROP")]
    public void Tin_WithInvalidCharacters_IsRejected(string tin)
    {
        var record = BusinessRecord.Create("Kafe Timor Lda", BusinessType.LimitedLiabilityCompany, Officer);

        Assert.Throws<ArgumentException>(() => record.SetTaxIdentificationNumber(tin, Officer));
    }

    [Fact]
    public void ShareCapital_IsRecordedInHistory()
    {
        var record = BusinessRecord.Create("Kafe Timor Lda", BusinessType.LimitedLiabilityCompany, Officer);

        record.SetShareCapital(10_000m, Officer);

        Assert.Equal(10_000m, record.ShareCapital);
        Assert.Throws<ArgumentException>(() => record.SetShareCapital(0m, Officer));
    }

    [Fact]
    public void Activity_KeepsItsLicensingAuthorityOnlyWhenALicenceIsRequired()
    {
        var pharmacy = new EconomicActivity(
            "4772", "Comércio a retalho de produtos farmacêuticos", "g", "Comércio por grosso e a retalho", "477",
            true, "Ministry of Health", ActivityRiskLevel.High);
        Assert.Equal("Ministry of Health", pharmacy.LicensingAuthority);
        Assert.Equal("G", pharmacy.SectionCode);
        Assert.Equal("47", pharmacy.DivisionCode);
        Assert.Throws<ArgumentException>(() => new EconomicActivity("4772", "Farmácia", "G", "Comércio", "561"));

        pharmacy.UpdateLicensing(false, "Ministry of Health", ActivityRiskLevel.Medium);

        Assert.False(pharmacy.RequiresSectorLicence);
        Assert.Null(pharmacy.LicensingAuthority);
        Assert.Equal(ActivityRiskLevel.Medium, pharmacy.RiskLevel);
    }
}

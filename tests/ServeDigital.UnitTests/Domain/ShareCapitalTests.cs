using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.UnitTests.Domain;

public class ShareCapitalTests
{
    private static readonly Guid Officer = Guid.NewGuid();

    private static RegistrationCase Capture(BusinessType type, decimal? capital, params ProposedPerson[] people) =>
        RegistrationCase.CreateAtCounter(
            "Kafe Timor",
            type,
            new ApplicantDetails("Maria Soares", "NationalId", "1234567890", "+670 7700 0000", null, ApplicantCapacity.Owner),
            new BusinessAddress("Dili", null, null, "Rua de Bemori 12"),
            [new ProposedActivity(Guid.NewGuid(), "5610", "Restaurant", true)],
            people,
            Officer,
            "CASE-20261030-CAPT",
            capital);

    private static ProposedPerson Person(string name, decimal? contribution) =>
        new(name, Guid.NewGuid().ToString("N")[..10], "Owner", null, contribution);

    [Fact]
    public void SoleTrader_NeedsNoShareCapital()
    {
        var c = Capture(BusinessType.SoleTrader, null, Person("Maria", null));

        Assert.Empty(c.MissingApplicationDetails());
    }

    [Fact]
    public void Lda_NeedsCapitalAndTwoShareholders()
    {
        Assert.Contains("the share capital", Capture(BusinessType.LimitedLiabilityCompany, null, Person("Maria", null)).MissingApplicationDetails());
        Assert.Contains("at least 2 shareholders with a capital contribution",
            Capture(BusinessType.LimitedLiabilityCompany, 5_000m, Person("Maria", 5_000m)).MissingApplicationDetails());
        Assert.Empty(Capture(BusinessType.LimitedLiabilityCompany, 5_000m, Person("Maria", 3_000m), Person("João", 2_000m)).MissingApplicationDetails());
    }

    [Fact]
    public void SingleShareholderCompany_NeedsExactlyOneShareholder()
    {
        var two = Capture(BusinessType.SingleShareholderCompany, 5_000m, Person("Maria", 3_000m), Person("João", 2_000m));
        var one = Capture(BusinessType.SingleShareholderCompany, 5_000m, Person("Maria", 5_000m), Person("Ana (manager)", null));

        Assert.Contains("exactly one shareholder with a capital contribution", two.MissingApplicationDetails());
        Assert.Empty(one.MissingApplicationDetails());
    }

    [Fact]
    public void Contributions_MustAddUpToTheShareCapital()
    {
        var c = Capture(BusinessType.LimitedLiabilityCompany, 10_000m, Person("Maria", 3_000m), Person("João", 2_000m));

        Assert.Contains(c.MissingApplicationDetails(), m => m.StartsWith("capital contributions that add up"));
    }

    [Fact]
    public void ZeroOrNegativeAmounts_AreRejected()
    {
        Assert.Throws<ArgumentException>(() => Person("Maria", 0m));
        Assert.Throws<ArgumentException>(() => Capture(BusinessType.LimitedLiabilityCompany, -1m, Person("Maria", null)));
    }
}

using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Common;
using ServeDigital.Domain.Registry;

namespace ServeDigital.UnitTests.Domain;

public class ReceiptAndActivityAdditionTests
{
    private static readonly Guid Applicant = Guid.NewGuid();

    [Theory]
    [InlineData("2026-10-26", "2026-11-02")] // Monday + 5 working days = next Monday
    [InlineData("2026-10-30", "2026-11-06")] // Friday + 5 working days = next Friday
    [InlineData("2026-10-31", "2026-11-06")] // Saturday counts from the following Monday
    public void WorkingDays_SkipWeekends(string start, string expected)
    {
        Assert.Equal(DateTime.Parse(expected), WorkingDays.Add(DateTime.Parse(start), 5));
    }

    [Fact]
    public void Receipt_KeepsItsNumber_AndMovesTheCollectionDateOnResubmission()
    {
        var c = RegistrationCase.Create("Kafe Timor Lda", BusinessType.LimitedLiabilityCompany, Applicant, "CASE-20261026-AAAA");
        TestApplications.FillIn(c);
        Assert.Throws<InvalidOperationException>(() => c.IssueReceipt("REC-2026-000001", DateTime.UtcNow));

        c.Submit(Applicant);
        c.IssueReceipt("REC-2026-000001", new DateTime(2026, 10, 26));
        c.RequestCorrection("Fix", [("Address", "Missing")], Guid.NewGuid());
        c.Submit(Applicant);
        c.IssueReceipt("REC-2026-000099", new DateTime(2026, 10, 30));

        Assert.Equal("REC-2026-000001", c.ReceiptNumber);
        Assert.Equal(new DateTime(2026, 11, 6), c.CollectionDueAtUtc);
    }

    [Fact]
    public void ActivityAddition_CarriesTheProposedActivities()
    {
        var c = RegistrationCase.CreateActivityAddition(
            Guid.NewGuid(),
            "Kafe Timor Lda",
            BusinessType.LimitedLiabilityCompany,
            [new ProposedActivity(Guid.NewGuid(), "4711", "Retail shop", false)],
            Applicant,
            "CASE-20261030-BBBB");

        Assert.Equal(CaseType.ActivityAddition, c.CaseType);
        Assert.Equal(CaseStatus.Draft, c.Status);
        Assert.Equal("4711", Assert.Single(c.ProposedActivities).ActivityCode);
    }

    [Fact]
    public void ActivityAddition_WithoutActivities_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => RegistrationCase.CreateActivityAddition(
            Guid.NewGuid(), "Kafe Timor Lda", BusinessType.LimitedLiabilityCompany, [], Applicant, "CASE-20261030-CCCC"));
    }
}

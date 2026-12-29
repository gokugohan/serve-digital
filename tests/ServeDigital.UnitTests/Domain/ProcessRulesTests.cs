using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;
using Xunit;

namespace ServeDigital.UnitTests.Domain;

/// <summary>Rules that hold whichever way an application reached SERVE.</summary>
public class ProcessRulesTests
{
    private static readonly Guid Starter = Guid.NewGuid();
    private static readonly Guid Reviewer = Guid.NewGuid();

    [Fact]
    public void OnlineRegistration_WithoutDetails_CannotBeSubmitted()
    {
        var c = RegistrationCase.Create("Online Lda", BusinessType.SoleTrader, Starter, "CASE-1");

        var ex = Assert.Throws<InvalidOperationException>(() => c.Submit(Starter));

        Assert.Contains("applicant details", ex.Message);
        Assert.Contains("business address", ex.Message);
        Assert.Equal(CaseStatus.Draft, c.Status);
    }

    [Fact]
    public void Incomplete_NeedsAReason_WhichTheApplicantSees()
    {
        var c = RegistrationCase.Create("Online Lda", BusinessType.SoleTrader, Starter, "CASE-1");
        TestApplications.FillIn(c);
        c.Submit(Starter);

        Assert.Throws<InvalidOperationException>(() => c.RecordCompletenessReview(CompletenessOutcome.Incomplete, " ", Reviewer));
        Assert.Equal(CaseStatus.Submitted, c.Status);
        Assert.Empty(c.CompletenessReviews);

        c.RecordCompletenessReview(CompletenessOutcome.Incomplete, "The ID copy is unreadable", Reviewer);
        Assert.Equal("The ID copy is unreadable", Assert.Single(c.CorrectionRequests).Instructions);
    }

    [Theory]
    [InlineData(CaseType.Amendment)]
    [InlineData(CaseType.Renewal)]
    [InlineData(CaseType.ActivityAddition)]
    [InlineData(CaseType.RegisterChange)]
    public void WhoeverStartedAChange_CannotDecideIt(CaseType type)
    {
        var business = Guid.NewGuid();
        ProposedActivity[] activities = [new(Guid.NewGuid(), "4711", "Shop", isPrimary: false)];
        var c = type switch
        {
            CaseType.Amendment => RegistrationCase.CreateAmendment(business, "New Lda", BusinessType.SoleTrader, Starter, "CASE-1", "Rebrand"),
            CaseType.Renewal => RegistrationCase.CreateRenewal(business, "Old Lda", BusinessType.SoleTrader, Starter, "CASE-1"),
            CaseType.ActivityAddition => RegistrationCase.CreateActivityAddition(business, "Old Lda", BusinessType.SoleTrader, activities, Starter, "CASE-1"),
            _ => RegistrationCase.CreateRegisterChange(business, "Old Lda", BusinessType.SoleTrader, activities, [], [], Starter, "CASE-1", "New shop"),
        };
        Assert.Equal(type, c.CaseType);
        c.Submit(Starter);
        c.RecordCompletenessReview(CompletenessOutcome.Complete, null, Reviewer);
        c.RecordReview("OK", "Approve", Reviewer);

        Assert.Throws<InvalidOperationException>(() => c.RecordDecision(DecisionOutcome.Approved, "Mine", Starter, business));
        c.RecordDecision(DecisionOutcome.Approved, "Independent", Guid.NewGuid(), business);

        Assert.Equal(CaseStatus.Approved, c.Status);
    }

    [Fact]
    public void RegisterChange_NeedsAtLeastOneChange()
    {
        Assert.Throws<ArgumentException>(() => RegistrationCase.CreateRegisterChange(
            Guid.NewGuid(), "Old Lda", BusinessType.SoleTrader, [], [], [], Starter, "CASE-1", "Nothing"));
    }

    [Fact]
    public void EndingThePrimaryActivity_PromotesTheLongestStandingOne()
    {
        var record = BusinessRecord.Create("Loja Lda", BusinessType.SoleTrader, Starter);
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var primary = record.AddActivity(Guid.NewGuid(), "5611", "Restaurant", true, start, Starter);
        var older = record.AddActivity(Guid.NewGuid(), "4711", "Shop", false, start.AddDays(1), Starter);
        record.AddActivity(Guid.NewGuid(), "4712", "Kiosk", false, start.AddDays(2), Starter);

        record.RemoveActivity(primary.Id, start.AddDays(5), Starter);
        record.EnsurePrimaryActivity(Starter);

        Assert.Equal(older.Id, record.Activities.Single(a => a.IsActive && a.IsPrimary).Id);
    }
}

using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.UnitTests.Domain;

public class DeadlineTests
{
    private static readonly DateTime Due = new(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(CaseStatus.InReview, null, "2026-10-30T00:00:00Z", "OnTrack")]
    [InlineData(CaseStatus.Submitted, null, "2026-11-01T12:00:00Z", "DueSoon")]
    [InlineData(CaseStatus.AwaitingDecision, null, "2026-11-03", "Overdue")]
    [InlineData(CaseStatus.Approved, "2026-11-01", "2026-11-09", "OnTime")]
    [InlineData(CaseStatus.Rejected, "2026-11-04", "2026-11-09", "Late")]
    [InlineData(CaseStatus.ReturnedForCorrection, null, "2026-11-09", null)] // the applicant must act
    public void DeadlineState_ReflectsWhoHoldsTheApplication(CaseStatus status, string? decided, string now, string? expected)
    {
        var decidedAt = decided is null ? (DateTime?)null : DateTime.Parse(decided).ToUniversalTime();

        Assert.Equal(expected, RegistrationCase.DeadlineState(status, Due, decidedAt, DateTime.Parse(now).ToUniversalTime()));
    }

    [Fact]
    public void NoDeadline_HasNoState()
    {
        Assert.Null(RegistrationCase.DeadlineState(CaseStatus.InReview, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void Resubmission_SetsANewDeadline_AndAllowsANewOverdueAlert()
    {
        var applicant = Guid.NewGuid();
        var c = RegistrationCase.Create("Kafe Timor Lda", BusinessType.SoleTrader, applicant, "CASE-20261026-DDDD");
        TestApplications.FillIn(c);
        c.Submit(applicant);
        c.IssueReceipt("REC-2026-000010", new DateTime(2026, 10, 1));
        Assert.True(c.IsOverdueAt(new DateTime(2026, 10, 20)));
        c.MarkOverdueNotified(new DateTime(2026, 10, 20));

        c.RequestCorrection("Fix", [("Address", "Missing")], Guid.NewGuid());
        Assert.False(c.IsOverdueAt(new DateTime(2026, 10, 21))); // the applicant holds it now

        c.Submit(applicant);
        c.IssueReceipt("REC-2026-000011", new DateTime(2026, 10, 26));

        Assert.Null(c.OverdueNotifiedAtUtc);
        Assert.False(c.IsOverdueAt(new DateTime(2026, 10, 27)));
    }
}

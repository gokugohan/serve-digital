using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.UnitTests.Domain;

public class CounterIntakeTests
{
    private static readonly Guid OfficerId = Guid.NewGuid();

    private static ApplicantDetails Applicant() =>
        new("Maria Soares", "NationalId", "1234567890", "+670 7700 0000", null, ApplicantCapacity.Owner);

    private static BusinessAddress Address() => new("Dili", "Nain Feto", "Bemori", "Rua de Bemori 12");

    private static RegistrationCase Capture(IEnumerable<ProposedActivity>? activities = null, IEnumerable<ProposedPerson>? people = null) =>
        RegistrationCase.CreateAtCounter(
            "Kafe Timor Lda",
            BusinessType.LimitedLiabilityCompany,
            Applicant(),
            Address(),
            activities ?? [new ProposedActivity(Guid.NewGuid(), "5610", "Restaurant and café", isPrimary: true)],
            people ?? Owners(),
            OfficerId,
            "CASE-20261025-TEST",
            shareCapital: 10_000m);

    /// <summary>A valid Lda: two shareholders whose contributions add up to the share capital.</summary>
    private static ProposedPerson[] Owners() =>
    [
        new ProposedPerson("Maria Soares", "1234567890", "Owner", "Timorese", 6_000m),
        new ProposedPerson("João Belo", "2234567890", "Partner", "Timorese", 4_000m),
    ];

    [Fact]
    public void CreateAtCounter_RecordsChannelApplicantAndOfficer()
    {
        var c = Capture();

        Assert.Equal(IntakeChannel.Counter, c.IntakeChannel);
        Assert.Equal(CaseStatus.Draft, c.Status);
        Assert.Equal("Maria Soares", c.Applicant!.FullName);
        Assert.Equal("Dili", c.Address!.Municipality);
        Assert.Equal(OfficerId, c.CreatedByUserId);
        Assert.Single(c.ProposedActivities);
        Assert.Equal(2, c.ProposedPeople.Count);
        Assert.Equal(10_000m, c.ShareCapital);
        Assert.Empty(c.MissingApplicationDetails());
        Assert.Contains("Maria Soares", c.StatusHistory.Single().Reason);
    }

    [Fact]
    public void Submit_CounterApplicationWithoutActivitiesOrPeople_IsRejected()
    {
        var c = Capture(activities: [], people: []);

        var ex = Assert.Throws<InvalidOperationException>(() => c.Submit(OfficerId));

        Assert.Contains("business activity", ex.Message);
        Assert.Contains("owner or representative", ex.Message);
        Assert.Equal(CaseStatus.Draft, c.Status);
    }

    [Fact]
    public void Submit_CounterApplicationWithoutPrimaryActivity_IsRejected()
    {
        var c = Capture(activities: [new ProposedActivity(Guid.NewGuid(), "5610", "Café", isPrimary: false)]);

        var ex = Assert.Throws<InvalidOperationException>(() => c.Submit(OfficerId));

        Assert.Contains("primary business activity", ex.Message);
    }

    [Fact]
    public void Submit_CompleteCounterApplication_Succeeds()
    {
        var c = Capture();

        c.Submit(OfficerId);

        Assert.Equal(CaseStatus.Submitted, c.Status);
    }

    [Fact]
    public void UpdateApplication_AllowedWhenReturnedForCorrection_RejectedAfterSubmission()
    {
        var c = Capture();
        c.Submit(OfficerId);

        Assert.Throws<InvalidOperationException>(() => c.UpdateApplication(
            "New Name Lda", BusinessType.SingleShareholderCompany, Applicant(), Address(), c.ProposedActivities, c.ProposedPeople, OfficerId));

        c.RequestCorrection("Fix the address", [("Address", "Street number missing")], OfficerId);
        c.UpdateApplication(
            "New Name Lda", BusinessType.SingleShareholderCompany, Applicant(),
            new BusinessAddress("Dili", null, null, "Rua de Bemori 12A"),
            [new ProposedActivity(Guid.NewGuid(), "5610", "Café", isPrimary: true)],
            Owners(),
            OfficerId,
            10_000m);

        Assert.Equal("New Name Lda", c.LegalName);
        Assert.Equal("Rua de Bemori 12A", c.Address!.StreetAddress);
    }

    [Fact]
    public void UpdateApplication_WithTwoPrimaryActivities_IsRejected()
    {
        var c = Capture();

        Assert.Throws<ArgumentException>(() => c.UpdateApplication(
            c.LegalName, c.BusinessType, Applicant(), Address(),
            [new ProposedActivity(Guid.NewGuid(), "5610", "Café", true), new ProposedActivity(Guid.NewGuid(), "4711", "Shop", true)],
            c.ProposedPeople, OfficerId));
    }

    [Fact]
    public void RecordDecision_ByReviewerOrCapturingOfficer_IsRejected()
    {
        var reviewer = Guid.NewGuid();
        var decider = Guid.NewGuid();
        var c = Capture();
        c.Submit(OfficerId);
        c.RecordCompletenessReview(CompletenessOutcome.Complete, null, reviewer);
        c.RecordReview("OK", "Approve", reviewer);

        Assert.Throws<InvalidOperationException>(() =>
            c.RecordDecision(DecisionOutcome.Approved, "Own review", reviewer, Guid.NewGuid()));
        Assert.Throws<InvalidOperationException>(() =>
            c.RecordDecision(DecisionOutcome.Approved, "Own intake", OfficerId, Guid.NewGuid()));

        c.RecordDecision(DecisionOutcome.Approved, "Independent", decider, Guid.NewGuid());
        Assert.Equal(CaseStatus.Approved, c.Status);
    }

    [Fact]
    public void Applicant_WithoutPhoneOrEmail_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            new ApplicantDetails("Maria Soares", "NationalId", "123", null, "  ", ApplicantCapacity.Owner));
    }

    [Fact]
    public void Applicant_BornInTheFuture_IsRejected()
    {
        var tomorrow = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);

        Assert.Throws<ArgumentException>(() =>
            new ApplicantDetails("Maria Soares", "NationalId", "123", "+670 7700 0000", null, ApplicantCapacity.Owner, dateOfBirth: tomorrow));
    }

    [Fact]
    public void Person_WithUndefinedCivilStatus_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            new ProposedPerson("Maria Soares", "123", "Owner", null, civilStatus: (CivilStatus)99));
    }

    [Fact]
    public void BusinessParticulars_AreKeptWithTheApplication()
    {
        var c = RegistrationCase.CreateAtCounter(
            "Kafe Timor Lda", BusinessType.SoleTrader, Applicant(), Address(), [], [], OfficerId, "CASE-20261031-PART",
            particulars: new BusinessParticulars(BusinessOrigin.Foreign, "+670 331 0000", null, "4", "TIN-1"));

        Assert.Equal(BusinessOrigin.Foreign, c.BusinessParticulars!.Origin);
        Assert.Equal("4", c.BusinessParticulars.ObjectClauseArticle);
    }

    [Fact]
    public void BusinessRecord_SetParticulars_RecordsHistory()
    {
        var record = BusinessRecord.Create("Kafe Timor Lda", BusinessType.LimitedLiabilityCompany, OfficerId);

        record.SetParticulars(BusinessOrigin.National, " +670 331 0000 ", "kafe@example.tl", OfficerId);

        Assert.Equal("+670 331 0000", record.ContactPhone);
        Assert.Contains(record.History, h => h.FieldName == "Particulars");
    }

    [Fact]
    public void OnlineDraft_IsNotSubjectToCounterCompletenessRule()
    {
        var c = RegistrationCase.Create("Online Lda", BusinessType.SoleTrader, Guid.NewGuid(), "CASE-20261025-ONLN");

        c.Submit(c.ApplicantId);

        Assert.Equal(CaseStatus.Submitted, c.Status);
    }

    [Fact]
    public void BusinessRecord_SetRegisteredAddress_RecordsHistory()
    {
        var record = BusinessRecord.Create("Kafe Timor Lda", BusinessType.LimitedLiabilityCompany, OfficerId);

        record.SetRegisteredAddress(Address(), OfficerId);

        Assert.Equal("Rua de Bemori 12, Bemori, Nain Feto, Dili", record.RegisteredAddress!.ToString());
        Assert.Contains(record.History, h => h.FieldName == "RegisteredAddress");
    }
}

using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.UnitTests.Domain;

public class RegistrationCaseTests
{
    private static readonly Guid TestApplicantId = Guid.NewGuid();
    private static readonly Guid TestOfficerId = Guid.NewGuid();
    private static readonly Guid TestSupervisorId = Guid.NewGuid();

    [Fact]
    public void Create_WithValidData_ReturnsDraftCaseWithInitialStatusHistory()
    {
        var regCase = RegistrationCase.Create(
            "Empresa Teste Lda",
            BusinessType.LimitedLiabilityCompany,
            TestApplicantId,
            "CASE-20261021-0001");
        TestApplications.FillIn(regCase);

        Assert.NotEqual(Guid.Empty, regCase.Id);
        Assert.Equal("CASE-20261021-0001", regCase.CaseReference);
        Assert.Equal(CaseType.NewRegistration, regCase.CaseType);
        Assert.Equal(CaseStatus.Draft, regCase.Status);
        Assert.Equal("Empresa Teste Lda", regCase.LegalName);
        Assert.Equal(BusinessType.LimitedLiabilityCompany, regCase.BusinessType);
        Assert.Equal(TestApplicantId, regCase.ApplicantId);
        Assert.Null(regCase.AssignedToUserId);
        Assert.Null(regCase.BusinessRecordId);
        Assert.Null(regCase.SubmittedAtUtc);

        Assert.Single(regCase.StatusHistory);
        var initialHistory = regCase.StatusHistory.First();
        Assert.Equal(CaseStatus.Draft, initialHistory.FromStatus);
        Assert.Equal(CaseStatus.Draft, initialHistory.ToStatus);
        Assert.Equal(TestApplicantId, initialHistory.ChangedByUserId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyLegalName_ThrowsArgumentException(string? legalName)
    {
        Assert.Throws<ArgumentException>(() =>
            RegistrationCase.Create(legalName!, BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001"));
    }

    [Fact]
    public void Create_WithLegalNameExceeding200Chars_ThrowsArgumentException()
    {
        var longName = new string('A', 201);
        Assert.Throws<ArgumentException>(() =>
            RegistrationCase.Create(longName, BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyCaseReference_ThrowsArgumentException(string? reference)
    {
        Assert.Throws<ArgumentException>(() =>
            RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, TestApplicantId, reference!));
    }

    [Fact]
    public void Create_WithEmptyApplicantId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, Guid.Empty, "CASE-20261021-0001"));
    }

    [Fact]
    public void Submit_FromDraft_TransitionsToSubmitted()
    {
        var regCase = RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001");
        TestApplications.FillIn(regCase);

        regCase.Submit(TestApplicantId);

        Assert.Equal(CaseStatus.Submitted, regCase.Status);
        Assert.NotNull(regCase.SubmittedAtUtc);
        Assert.Equal(2, regCase.StatusHistory.Count);

        var transition = regCase.StatusHistory.Last();
        Assert.Equal(CaseStatus.Draft, transition.FromStatus);
        Assert.Equal(CaseStatus.Submitted, transition.ToStatus);
        Assert.Equal(TestApplicantId, transition.ChangedByUserId);
    }

    [Fact]
    public void Assign_SetsAssigneeAndRecordsAssignment()
    {
        var regCase = RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001");
        TestApplications.FillIn(regCase);
        regCase.Submit(TestApplicantId);

        regCase.Assign(TestOfficerId, TestSupervisorId, "Assigned to review");

        Assert.Equal(TestOfficerId, regCase.AssignedToUserId);
        Assert.Single(regCase.Assignments);
        var assignment = regCase.Assignments.First();
        Assert.Equal(TestOfficerId, assignment.AssignedToUserId);
        Assert.Equal(TestSupervisorId, assignment.AssignedByUserId);
        Assert.Equal("Assigned to review", assignment.Notes);
    }

    [Fact]
    public void StartCompletenessCheck_FromSubmitted_TransitionsStatus()
    {
        var regCase = RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001");
        TestApplications.FillIn(regCase);
        regCase.Submit(TestApplicantId);

        regCase.StartCompletenessCheck(TestOfficerId);

        Assert.Equal(CaseStatus.CompletenessCheck, regCase.Status);
    }

    [Fact]
    public void StartCompletenessCheck_FromDraft_ThrowsInvalidOperationException()
    {
        var regCase = RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001");
        TestApplications.FillIn(regCase);

        Assert.Throws<InvalidOperationException>(() => regCase.StartCompletenessCheck(TestOfficerId));
    }

    [Fact]
    public void RecordCompletenessReview_Complete_TransitionsToInReview()
    {
        var regCase = RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001");
        TestApplications.FillIn(regCase);
        regCase.Submit(TestApplicantId);
        regCase.StartCompletenessCheck(TestOfficerId);

        regCase.RecordCompletenessReview(CompletenessOutcome.Complete, "All forms present", TestOfficerId);

        Assert.Equal(CaseStatus.InReview, regCase.Status);
        Assert.Single(regCase.CompletenessReviews);
        Assert.Equal(CompletenessOutcome.Complete, regCase.CompletenessReviews.First().Outcome);
    }

    [Fact]
    public void RecordCompletenessReview_Incomplete_TransitionsToReturnedForCorrection()
    {
        var regCase = RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001");
        TestApplications.FillIn(regCase);
        regCase.Submit(TestApplicantId);
        regCase.StartCompletenessCheck(TestOfficerId);

        regCase.RecordCompletenessReview(CompletenessOutcome.Incomplete, "Missing ID proof", TestOfficerId);

        Assert.Equal(CaseStatus.ReturnedForCorrection, regCase.Status);
    }

    [Fact]
    public void RequestCorrection_AddsItemsAndTransitionsToReturnedForCorrection()
    {
        var regCase = RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001");
        TestApplications.FillIn(regCase);
        regCase.Submit(TestApplicantId);
        regCase.StartCompletenessCheck(TestOfficerId);

        var items = new List<(string, string)>
        {
            ("ID Document", "Copy of passport is illegible"),
            ("Address", "Municipality does not match postal code")
        };

        regCase.RequestCorrection("Please re-upload clearer documents.", items, TestOfficerId);

        Assert.Equal(CaseStatus.ReturnedForCorrection, regCase.Status);
        Assert.Single(regCase.CorrectionRequests);
        var request = regCase.CorrectionRequests.First();
        Assert.Equal(2, request.Items.Count);
    }

    [Fact]
    public void Resubmit_FromReturnedForCorrection_TransitionsToSubmitted()
    {
        var regCase = RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001");
        TestApplications.FillIn(regCase);
        regCase.Submit(TestApplicantId);
        regCase.StartCompletenessCheck(TestOfficerId);
        regCase.RecordCompletenessReview(CompletenessOutcome.Incomplete, "Missing files", TestOfficerId);

        Assert.Equal(CaseStatus.ReturnedForCorrection, regCase.Status);

        regCase.Submit(TestApplicantId);

        Assert.Equal(CaseStatus.Submitted, regCase.Status);
    }

    [Fact]
    public void RecordReview_FromInReview_TransitionsToAwaitingDecision()
    {
        var regCase = RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001");
        TestApplications.FillIn(regCase);
        regCase.Submit(TestApplicantId);
        regCase.StartCompletenessCheck(TestOfficerId);
        regCase.RecordCompletenessReview(CompletenessOutcome.Complete, "OK", TestOfficerId);

        regCase.RecordReview("Statutes conform to Commercial Companies Law", "Recommend approval", TestOfficerId);

        Assert.Equal(CaseStatus.AwaitingDecision, regCase.Status);
        Assert.Single(regCase.Reviews);
        var review = regCase.Reviews.First();
        Assert.Equal("Recommend approval", review.Recommendation);
    }

    [Fact]
    public void RecordDecision_Approved_SetsBusinessRecordIdAndTransitionsToApproved()
    {
        var regCase = RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001");
        TestApplications.FillIn(regCase);
        regCase.Submit(TestApplicantId);
        regCase.StartCompletenessCheck(TestOfficerId);
        regCase.RecordCompletenessReview(CompletenessOutcome.Complete, "OK", TestOfficerId);
        regCase.RecordReview("Conforms", "Approve", TestOfficerId);

        var businessRecordId = Guid.NewGuid();
        regCase.RecordDecision(DecisionOutcome.Approved, "All legal requirements satisfied", TestSupervisorId, businessRecordId);

        Assert.Equal(CaseStatus.Approved, regCase.Status);
        Assert.Equal(businessRecordId, regCase.BusinessRecordId);
        Assert.Single(regCase.Decisions);
        var decision = regCase.Decisions.First();
        Assert.Equal(DecisionOutcome.Approved, decision.Outcome);
    }

    [Fact]
    public void RecordDecision_Approved_WithoutBusinessRecordId_ThrowsArgumentException()
    {
        var regCase = RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001");
        TestApplications.FillIn(regCase);
        regCase.Submit(TestApplicantId);
        regCase.StartCompletenessCheck(TestOfficerId);
        regCase.RecordCompletenessReview(CompletenessOutcome.Complete, "OK", TestOfficerId);
        regCase.RecordReview("Conforms", "Approve", TestOfficerId);

        Assert.Throws<ArgumentException>(() =>
            regCase.RecordDecision(DecisionOutcome.Approved, "Reasons", TestSupervisorId, null));
    }

    [Fact]
    public void RecordDecision_Rejected_TransitionsToRejected()
    {
        var regCase = RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001");
        TestApplications.FillIn(regCase);
        regCase.Submit(TestApplicantId);
        regCase.StartCompletenessCheck(TestOfficerId);
        regCase.RecordCompletenessReview(CompletenessOutcome.Complete, "OK", TestOfficerId);
        regCase.RecordReview("Failed eligibility", "Reject", TestOfficerId);

        regCase.RecordDecision(DecisionOutcome.Rejected, "Prohibited business object", TestSupervisorId);

        Assert.Equal(CaseStatus.Rejected, regCase.Status);
        Assert.Null(regCase.BusinessRecordId);
        Assert.Single(regCase.Decisions);
    }

    [Fact]
    public void RecordDecision_FromDraft_ThrowsInvalidOperationException()
    {
        var regCase = RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001");
        TestApplications.FillIn(regCase);

        Assert.Throws<InvalidOperationException>(() =>
            regCase.RecordDecision(DecisionOutcome.Approved, "Reasons", TestSupervisorId, Guid.NewGuid()));
    }

    [Fact]
    public void Close_FromApproved_TransitionsToClosed()
    {
        var regCase = RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001");
        TestApplications.FillIn(regCase);
        regCase.Submit(TestApplicantId);
        regCase.StartCompletenessCheck(TestOfficerId);
        regCase.RecordCompletenessReview(CompletenessOutcome.Complete, "OK", TestOfficerId);
        regCase.RecordReview("Conforms", "Approve", TestOfficerId);
        regCase.RecordDecision(DecisionOutcome.Approved, "Approved", TestSupervisorId, Guid.NewGuid());

        regCase.Close(TestOfficerId, "Processing completed and certificate issued");

        Assert.Equal(CaseStatus.Closed, regCase.Status);
    }

    [Fact]
    public void Close_FromDraft_ThrowsInvalidOperationException()
    {
        var regCase = RegistrationCase.Create("Valid Name", BusinessType.SoleTrader, TestApplicantId, "CASE-20261021-0001");
        TestApplications.FillIn(regCase);

        Assert.Throws<InvalidOperationException>(() =>
            regCase.Close(TestOfficerId, "Attempt close"));
    }

    // ── Extended Case Types (M6: Amendments and Renewals) ───────────────────

    [Fact]
    public void CreateAmendment_WithValidParameters_InitializesDraftAmendmentCase()
    {
        var businessRecordId = Guid.NewGuid();
        var amendmentCase = RegistrationCase.CreateAmendment(
            businessRecordId,
            "Amended Name Ltd",
            BusinessType.LimitedLiabilityCompany,
            TestApplicantId,
            "CASE-20261021-AMD1",
            "Changing corporate legal form to LLC");

        Assert.NotEqual(Guid.Empty, amendmentCase.Id);
        Assert.Equal(CaseType.Amendment, amendmentCase.CaseType);
        Assert.Equal(CaseStatus.Draft, amendmentCase.Status);
        Assert.Equal(businessRecordId, amendmentCase.BusinessRecordId);
        Assert.Equal("Amended Name Ltd", amendmentCase.LegalName);
        Assert.Equal(BusinessType.LimitedLiabilityCompany, amendmentCase.BusinessType);
        Assert.Equal("Changing corporate legal form to LLC", amendmentCase.ChangeReason);
        Assert.Single(amendmentCase.StatusHistory);
    }

    [Fact]
    public void CreateAmendment_WithEmptyChangeReason_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            RegistrationCase.CreateAmendment(
                Guid.NewGuid(),
                "Amended Name Ltd",
                BusinessType.LimitedLiabilityCompany,
                TestApplicantId,
                "CASE-20261021-AMD1",
                ""));
    }

    [Fact]
    public void CreateRenewal_WithValidParameters_InitializesDraftRenewalCase()
    {
        var businessRecordId = Guid.NewGuid();
        var renewalCase = RegistrationCase.CreateRenewal(
            businessRecordId,
            "Renewing Company Ltd",
            BusinessType.LimitedLiabilityCompany,
            TestApplicantId,
            "CASE-20261021-RNW1",
            "Annual license renewal");

        Assert.NotEqual(Guid.Empty, renewalCase.Id);
        Assert.Equal(CaseType.Renewal, renewalCase.CaseType);
        Assert.Equal(CaseStatus.Draft, renewalCase.Status);
        Assert.Equal(businessRecordId, renewalCase.BusinessRecordId);
        Assert.Equal("Renewing Company Ltd", renewalCase.LegalName);
        Assert.Equal("Annual license renewal", renewalCase.ChangeReason);
        Assert.Single(renewalCase.StatusHistory);
    }
}

using ServeDigital.Domain.Registry;

namespace ServeDigital.UnitTests.Domain;

/// <summary>
/// Unit tests for the <see cref="BusinessRecord"/> aggregate root.
/// These tests exercise domain invariants without any infrastructure dependencies.
/// </summary>
public class BusinessRecordTests
{
    private static readonly Guid TestUserId = Guid.NewGuid();

    // ── Creation ──────────────────────────────────────────────────────────────

    [Fact]
    public void Create_WithValidInputs_ReturnsRecordInDraftStatus()
    {
        var record = BusinessRecord.Create("Timor Coffee Co.", BusinessType.SoleTrader, TestUserId);

        Assert.Equal("Timor Coffee Co.", record.LegalName);
        Assert.Equal(BusinessType.SoleTrader, record.BusinessType);
        Assert.Equal(BusinessStatus.Draft, record.Status);
        Assert.NotEqual(Guid.Empty, record.Id);
        Assert.Null(record.BusinessNumber);
        Assert.Equal(TestUserId, record.CreatedByUserId);
        Assert.Equal(TestUserId, record.UpdatedByUserId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithEmptyLegalName_ThrowsArgumentException(string? legalName)
    {
        var ex = Assert.Throws<ArgumentException>(
            () => BusinessRecord.Create(legalName!, BusinessType.SingleShareholderCompany, TestUserId));

        Assert.Equal("legalName", ex.ParamName);
    }

    [Fact]
    public void Create_WithLegalNameExceeding200Chars_ThrowsArgumentException()
    {
        var longName = new string('A', 201);

        var ex = Assert.Throws<ArgumentException>(
            () => BusinessRecord.Create(longName, BusinessType.LimitedLiabilityCompany, TestUserId));

        Assert.Equal("legalName", ex.ParamName);
    }

    [Fact]
    public void Create_TrimsLeadingAndTrailingWhitespace()
    {
        var record = BusinessRecord.Create("  Cafe Dili  ", BusinessType.SoleTrader, TestUserId);

        Assert.Equal("Cafe Dili", record.LegalName);
    }

    [Fact]
    public void Create_SetsCreatedAtUtcApproximatelyNow()
    {
        var before = DateTime.UtcNow.AddSeconds(-1);
        var record = BusinessRecord.Create("Test Business", BusinessType.SingleShareholderCompany, TestUserId);
        var after = DateTime.UtcNow.AddSeconds(1);

        Assert.InRange(record.CreatedAtUtc, before, after);
        Assert.InRange(record.UpdatedAtUtc, before, after);
    }

    // ── UpdateLegalName ───────────────────────────────────────────────────────

    [Fact]
    public void UpdateLegalName_WithValidName_UpdatesNameAndTimestamp()
    {
        var record = BusinessRecord.Create("Old Name", BusinessType.SoleTrader, TestUserId);
        var updaterId = Guid.NewGuid();

        record.UpdateLegalName("New Name Ltd.", updaterId);

        Assert.Equal("New Name Ltd.", record.LegalName);
        Assert.Equal(updaterId, record.UpdatedByUserId);
    }

    [Fact]
    public void UpdateLegalName_WithBlankName_ThrowsArgumentException()
    {
        var record = BusinessRecord.Create("Original", BusinessType.SoleTrader, TestUserId);

        Assert.Throws<ArgumentException>(() => record.UpdateLegalName("  ", TestUserId));
    }

    // ── AssignBusinessNumber ──────────────────────────────────────────────────

    [Fact]
    public void AssignBusinessNumber_SetsBusinessNumberAndUpdater()
    {
        var record = BusinessRecord.Create("Test Corp", BusinessType.LimitedLiabilityCompany, TestUserId);
        var officerId = Guid.NewGuid();

        record.AssignBusinessNumber("BN-2026-00001", officerId);

        Assert.Equal("BN-2026-00001", record.BusinessNumber);
        Assert.Equal(officerId, record.UpdatedByUserId);
    }

    [Fact]
    public void AssignBusinessNumber_WithBlankNumber_ThrowsArgumentException()
    {
        var record = BusinessRecord.Create("Test Corp", BusinessType.LimitedLiabilityCompany, TestUserId);

        Assert.Throws<ArgumentException>(() => record.AssignBusinessNumber("", TestUserId));
    }

    // ── BusinessStatus enum ───────────────────────────────────────────────────

    [Fact]
    public void BusinessStatus_HasExpectedValues()
    {
        Assert.Equal(0, (int)BusinessStatus.Draft);
        Assert.Equal(1, (int)BusinessStatus.UnderReview);
        Assert.Equal(2, (int)BusinessStatus.Active);
        Assert.Equal(3, (int)BusinessStatus.Suspended);
        Assert.Equal(4, (int)BusinessStatus.Cancelled);
        Assert.Equal(5, (int)BusinessStatus.Revoked);
        Assert.Equal(6, (int)BusinessStatus.Archived);
    }

    // ── Update and History ───────────────────────────────────────────────────

    [Fact]
    public void Update_ChangesFieldsAndAppendsHistory()
    {
        var record = BusinessRecord.Create("Initial Name", BusinessType.SoleTrader, TestUserId);
        var officerId = Guid.NewGuid();

        record.Update("Updated Name Ltd", BusinessType.LimitedLiabilityCompany, officerId, "Conversion to LLC");

        Assert.Equal("Updated Name Ltd", record.LegalName);
        Assert.Equal(BusinessType.LimitedLiabilityCompany, record.BusinessType);
        Assert.Equal(officerId, record.UpdatedByUserId);
        Assert.Equal(2, record.History.Count);

        var nameHistory = record.History.FirstOrDefault(h => h.FieldName == "LegalName");
        Assert.NotNull(nameHistory);
        Assert.Equal("Initial Name", nameHistory.OldValue);
        Assert.Equal("Updated Name Ltd", nameHistory.NewValue);
        Assert.Equal(officerId, nameHistory.ChangedByUserId);
        Assert.Equal("Conversion to LLC", nameHistory.ChangeReason);

        var typeHistory = record.History.FirstOrDefault(h => h.FieldName == "BusinessType");
        Assert.NotNull(typeHistory);
        Assert.Equal(BusinessType.SoleTrader.ToString(), typeHistory.OldValue);
        Assert.Equal(BusinessType.LimitedLiabilityCompany.ToString(), typeHistory.NewValue);
        Assert.Equal(officerId, typeHistory.ChangedByUserId);
    }

    [Fact]
    public void Update_WithSameValues_DoesNotAppendHistory()
    {
        var record = BusinessRecord.Create("Same Name", BusinessType.SoleTrader, TestUserId);
        var officerId = Guid.NewGuid();

        record.Update("Same Name", BusinessType.SoleTrader, officerId, "No-op update");

        Assert.Equal("Same Name", record.LegalName);
        Assert.Equal(BusinessType.SoleTrader, record.BusinessType);
        Assert.Empty(record.History);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Update_WithEmptyLegalName_ThrowsArgumentException(string? emptyName)
    {
        var record = BusinessRecord.Create("Valid Name", BusinessType.SoleTrader, TestUserId);

        Assert.Throws<ArgumentException>(() =>
            record.Update(emptyName!, BusinessType.SoleTrader, TestUserId));
    }

    // ── Lifecycle Transitions ────────────────────────────────────────────────

    [Fact]
    public void DeclareCommencement_FromDraft_RecordsDeclarationAndActivates()
    {
        var record = BusinessRecord.Create("Draft Co", BusinessType.SoleTrader, TestUserId);
        var officerId = Guid.NewGuid();
        record.AddActivity(Guid.NewGuid(), "5610", "Restaurant", isPrimary: true, DateTime.UtcNow, officerId);

        record.DeclareCommencement("Maria Soares", officerId);

        Assert.Equal(BusinessStatus.Active, record.Status);
        Assert.Equal("Maria Soares", record.CommencementDeclaredBy);
        Assert.NotNull(record.CommencementDeclaredAtUtc);
        var declaration = Assert.Single(record.History, h => h.FieldName == "CommencementDeclared");
        Assert.Contains("5610", declaration.NewValue);
        var statusHistory = record.History.Last();
        Assert.Equal("Status", statusHistory.FieldName);
        Assert.Equal(BusinessStatus.Draft.ToString(), statusHistory.OldValue);
        Assert.Equal(BusinessStatus.Active.ToString(), statusHistory.NewValue);
        Assert.Equal(officerId, statusHistory.ChangedByUserId);
    }

    [Fact]
    public void DeclareCommencement_WithoutActivities_IsRejected()
    {
        var record = BusinessRecord.Create("Draft Co", BusinessType.SoleTrader, TestUserId);

        Assert.Throws<InvalidOperationException>(() => record.DeclareCommencement("Maria Soares", TestUserId));
        Assert.Equal(BusinessStatus.Draft, record.Status);
    }

    [Fact]
    public void Activate_NewBusinessWithoutCommencement_IsRejected()
    {
        var record = BusinessRecord.Create("Draft Co", BusinessType.SoleTrader, TestUserId);

        Assert.Throws<InvalidOperationException>(() => record.Activate(TestUserId));
    }

    [Fact]
    public void Activate_SuspendedBusiness_Reactivates()
    {
        var record = BusinessRecord.Create("Draft Co", BusinessType.SoleTrader, TestUserId);
        Commence(record);
        record.Suspend(TestUserId, "Inspection pending");

        record.Activate(TestUserId);

        Assert.Equal(BusinessStatus.Active, record.Status);
    }

    [Fact]
    public void Activate_FromActive_ThrowsInvalidOperationException()
    {
        var record = BusinessRecord.Create("Draft Co", BusinessType.SoleTrader, TestUserId);
        Commence(record);

        Assert.Throws<InvalidOperationException>(() => record.Activate(TestUserId));
    }

    [Fact]
    public void Suspend_FromActive_TransitionsToSuspended()
    {
        var record = BusinessRecord.Create("Active Co", BusinessType.SingleShareholderCompany, TestUserId);
        Commence(record);
        var officerId = Guid.NewGuid();

        record.Suspend(officerId, "Regulatory compliance failure");

        Assert.Equal(BusinessStatus.Suspended, record.Status);
        Assert.Equal(officerId, record.UpdatedByUserId);

        var suspendHistory = record.History.Last();
        Assert.Equal("Status", suspendHistory.FieldName);
        Assert.Equal(BusinessStatus.Active.ToString(), suspendHistory.OldValue);
        Assert.Equal(BusinessStatus.Suspended.ToString(), suspendHistory.NewValue);
        Assert.Equal("Regulatory compliance failure", suspendHistory.ChangeReason);
    }

    [Fact]
    public void Suspend_WithEmptyReason_ThrowsArgumentException()
    {
        var record = BusinessRecord.Create("Active Co", BusinessType.SingleShareholderCompany, TestUserId);
        Commence(record);

        Assert.Throws<ArgumentException>(() => record.Suspend(TestUserId, "  "));
    }

    [Fact]
    public void Revoke_FromActive_TransitionsToRevoked()
    {
        var record = BusinessRecord.Create("Active Co", BusinessType.SoleTrader, TestUserId);
        Commence(record);
        var officerId = Guid.NewGuid();

        record.Revoke(officerId, "Court ordered liquidation");

        Assert.Equal(BusinessStatus.Revoked, record.Status);
        Assert.Equal(officerId, record.UpdatedByUserId);

        var revokeHistory = record.History.Last();
        Assert.Equal("Status", revokeHistory.FieldName);
        Assert.Equal(BusinessStatus.Active.ToString(), revokeHistory.OldValue);
        Assert.Equal(BusinessStatus.Revoked.ToString(), revokeHistory.NewValue);
        Assert.Equal("Court ordered liquidation", revokeHistory.ChangeReason);
    }

    [Fact]
    public void Revoke_FromDraft_ThrowsInvalidOperationException()
    {
        var record = BusinessRecord.Create("Draft Co", BusinessType.SoleTrader, TestUserId);

        Assert.Throws<InvalidOperationException>(() => record.Revoke(TestUserId, "Cannot revoke draft"));
    }

    [Fact]
    public void Revoke_WithEmptyReason_ThrowsArgumentException()
    {
        var record = BusinessRecord.Create("Active Co", BusinessType.SoleTrader, TestUserId);
        Commence(record);

        Assert.Throws<ArgumentException>(() => record.Revoke(TestUserId, ""));
    }

    // ── AuditEvent ────────────────────────────────────────────────────────────

    [Fact]
    public void AuditEvent_Create_WithValidInputs_ReturnsImmutableRecord()
    {
        var actor = Guid.NewGuid();

        var evt = ServeDigital.Domain.Governance.AuditEvent.Create(
            actionType: "BusinessRecord.Created",
            targetEntityType: "BusinessRecord",
            targetEntityId: Guid.NewGuid().ToString(),
            outcome: "Success",
            actorUserId: actor,
            detail: "LegalName=Test");

        Assert.NotEqual(Guid.Empty, evt.Id);
        Assert.Equal("BusinessRecord.Created", evt.ActionType);
        Assert.Equal("Success", evt.Outcome);
        Assert.Equal(actor, evt.ActorUserId);
    }

    [Fact]
    public void AuditEvent_Create_WithEmptyActionType_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            ServeDigital.Domain.Governance.AuditEvent.Create(
                actionType: "",
                targetEntityType: "BusinessRecord",
                targetEntityId: "1",
                outcome: "Success",
                actorUserId: null));
    }

    // ── Extended Services (M6: Activities, Representatives, Renewals) ───────

    [Fact]
    public void AddActivity_AppendsToActivitiesAndHistory()
    {
        var record = BusinessRecord.Create("Test Lda", BusinessType.LimitedLiabilityCompany, TestUserId);

        var activity = record.AddActivity(Guid.NewGuid(), "62010", "Computer programming activities", isPrimary: true, DateTime.UtcNow, TestUserId);

        Assert.Single(record.Activities);
        Assert.Equal("62010", activity.ActivityCode);
        Assert.True(activity.IsPrimary);
        Assert.Contains(record.History, h => h.FieldName == "ActivityAdded");
    }

    [Fact]
    public void AddActivity_WhenPrimary_DemotesPreviousPrimaryActivity()
    {
        var record = BusinessRecord.Create("Test Lda", BusinessType.LimitedLiabilityCompany, TestUserId);

        var first = record.AddActivity(Guid.NewGuid(), "62010", "Programming", isPrimary: true, DateTime.UtcNow, TestUserId);
        var second = record.AddActivity(Guid.NewGuid(), "62020", "Consultancy", isPrimary: true, DateTime.UtcNow, TestUserId);

        Assert.Equal(2, record.Activities.Count);
        Assert.False(first.IsPrimary);
        Assert.True(second.IsPrimary);
    }

    [Fact]
    public void RemoveActivity_EndsActivityAndAppendsHistory()
    {
        var record = BusinessRecord.Create("Test Lda", BusinessType.LimitedLiabilityCompany, TestUserId);

        var start = DateTime.UtcNow.AddMonths(-6);
        var act = record.AddActivity(Guid.NewGuid(), "62010", "Programming", isPrimary: true, start, TestUserId);

        var end = DateTime.UtcNow;
        record.RemoveActivity(act.Id, end, TestUserId);

        Assert.Equal(end, act.EndDate);
        Assert.Contains(record.History, h => h.FieldName == "ActivityRemoved");
    }

    [Fact]
    public void AddRepresentative_AppendsToRepresentativesAndHistory()
    {
        var record = BusinessRecord.Create("Test Lda", BusinessType.LimitedLiabilityCompany, TestUserId);
        Commence(record);

        var rep = record.AddRepresentative("Ana Belo", "TL-00123", "Director", DateTime.UtcNow, "Elected", TestUserId);

        Assert.Single(record.Representatives);
        Assert.Equal("Ana Belo", rep.FullName);
        Assert.True(rep.IsActive);
        Assert.Contains(record.History, h => h.FieldName == "RepresentativeAdded");
    }

    [Fact]
    public void RevokeRepresentative_DeactivatesAndAppendsHistory()
    {
        var record = BusinessRecord.Create("Test Lda", BusinessType.LimitedLiabilityCompany, TestUserId);
        Commence(record);

        var rep = record.AddRepresentative("Ana Belo", "TL-00123", "Director", DateTime.UtcNow.AddYears(-1), "Elected", TestUserId);

        record.RevokeRepresentative(rep.Id, DateTime.UtcNow, "Term concluded", TestUserId);

        Assert.False(rep.IsActive);
        Assert.Contains(record.History, h => h.FieldName == "RepresentativeRevoked");
    }

    [Fact]
    public void Renew_ExtendsExpirationDateAndAppendsHistory()
    {
        var record = BusinessRecord.Create("Renewable Lda", BusinessType.LimitedLiabilityCompany, TestUserId);
        Commence(record);

        record.Renew(2, TestUserId, "2-year biennial renewal");

        Assert.NotNull(record.ExpirationDateUtc);
        Assert.NotNull(record.LastRenewedAtUtc);
        Assert.True(record.ExpirationDateUtc > DateTime.UtcNow.AddMonths(23));
        Assert.Contains(record.History, h => h.FieldName == "Renewal");
    }

    [Fact]
    public void Renew_WhenSuspended_ExtendsValidityButStaysSuspended()
    {
        var record = BusinessRecord.Create("Renewable Lda", BusinessType.LimitedLiabilityCompany, TestUserId);
        Commence(record);
        record.Suspend(TestUserId, "Expired license");

        Assert.Equal(BusinessStatus.Suspended, record.Status);

        record.Renew(1, TestUserId, "License renewal");

        Assert.NotNull(record.ExpirationDateUtc);
        Assert.Equal(BusinessStatus.Suspended, record.Status);

        record.Activate(TestUserId); // lifting the suspension is its own decision
        Assert.Equal(BusinessStatus.Active, record.Status);
    }

    /// <summary>Takes a new business through certificate collection and commencement, making it active.</summary>
    private static void Commence(BusinessRecord record)
    {
        record.AddActivity(Guid.NewGuid(), "5610", "Restaurant", isPrimary: true, DateTime.UtcNow, TestUserId);
        record.DeclareCommencement("Maria Soares", TestUserId);
    }
}

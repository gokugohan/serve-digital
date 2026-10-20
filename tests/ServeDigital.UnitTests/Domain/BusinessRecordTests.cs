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
            () => BusinessRecord.Create(legalName!, BusinessType.Partnership, TestUserId));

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
        var record = BusinessRecord.Create("Test Business", BusinessType.Partnership, TestUserId);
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
}

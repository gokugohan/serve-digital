using ServeDigital.Domain.Registry;

namespace ServeDigital.UnitTests.Domain;

public class NameReservationTests
{
    private static readonly Guid Applicant = Guid.NewGuid();
    private static readonly Guid Officer = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 10, 30, 9, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("Kafe Timor Lda", "kafe timor")]
    [InlineData("KAFÉ TIMOR, S.A.", "kafe timor")]
    [InlineData("Kafe Timor Unipessoal Lda.", "kafe timor")]
    public void Distinctive_IgnoresLegalFormCaseAccentsAndPunctuation(string name, string expected)
    {
        Assert.Equal(expected, BusinessName.Distinctive(name));
    }

    [Fact]
    public void NameWithOnlyALegalForm_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => new NameReservation("Lda.", Applicant));
    }

    [Fact]
    public void Approve_IssuesCertificateValidFor60Days()
    {
        var r = new NameReservation("Kafe Timor Lda", Applicant);

        r.Approve("CAF-2026-000001", Officer, Now);

        Assert.True(r.IsValidAt(Now.AddDays(59)));
        Assert.False(r.IsValidAt(Now.AddDays(60)));
        Assert.Equal(Now.AddDays(NameReservation.ValidityDays), r.ExpiresAtUtc);
    }

    [Fact]
    public void Decision_CanOnlyBeMadeOnce()
    {
        var r = new NameReservation("Kafe Timor Lda", Applicant);
        r.Reject("Misleading name", Officer, Now);

        Assert.Throws<InvalidOperationException>(() => r.Approve("CAF-2026-000002", Officer, Now));
    }

    [Fact]
    public void Certificate_IsHeldByOneApplication_ReleasedOnRejection_AndConsumedOnApproval()
    {
        var r = new NameReservation("Kafe Timor Lda", Applicant);
        r.Approve("CAF-2026-000003", Officer, Now);
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        r.HoldFor(first, Now);
        Assert.Throws<InvalidOperationException>(() => r.HoldFor(second, Now));

        r.Release();
        r.HoldFor(second, Now);
        r.Consume(second, Now);

        Assert.False(r.IsValidAt(Now));
    }

    [Fact]
    public void ExpiredCertificate_CannotBeUsed()
    {
        var r = new NameReservation("Kafe Timor Lda", Applicant);
        r.Approve("CAF-2026-000004", Officer, Now);

        Assert.Throws<InvalidOperationException>(() => r.HoldFor(Guid.NewGuid(), Now.AddDays(61)));
    }
}

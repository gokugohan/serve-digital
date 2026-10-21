using ServeDigital.Domain.Registry;
using Xunit;

namespace ServeDigital.UnitTests.Domain;

public class BusinessRepresentativeTests
{
    [Fact]
    public void Create_WithValidParameters_SetsPropertiesCorrectly()
    {
        var recordId = Guid.NewGuid();
        var rep = new BusinessRepresentative(
            recordId,
            "Maria Da Silva",
            "TL-ID-123456",
            "LegalRepresentative",
            DateTime.UtcNow,
            "Authorized via statutory proxy");

        Assert.NotEqual(Guid.Empty, rep.Id);
        Assert.Equal(recordId, rep.BusinessRecordId);
        Assert.Equal("Maria Da Silva", rep.FullName);
        Assert.Equal("TL-ID-123456", rep.IdentificationNumber);
        Assert.Equal("LegalRepresentative", rep.Role);
        Assert.True(rep.IsActive);
        Assert.Null(rep.RevokedDate);
        Assert.Equal("Authorized via statutory proxy", rep.Notes);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyName_ThrowsArgumentException(string name)
    {
        Assert.Throws<ArgumentException>(() => new BusinessRepresentative(
            Guid.NewGuid(),
            name,
            "TL-ID-123456",
            "Director",
            DateTime.UtcNow));
    }

    [Fact]
    public void Revoke_WithValidDate_DeactivatesRepresentative()
    {
        var appointed = DateTime.UtcNow.AddMonths(-6);
        var rep = new BusinessRepresentative(
            Guid.NewGuid(),
            "Joao Pinto",
            "TL-ID-999888",
            "PowerOfAttorneyHolder",
            appointed);

        var revoked = DateTime.UtcNow;
        rep.Revoke(revoked, "Power of attorney expired");

        Assert.False(rep.IsActive);
        Assert.Equal(revoked, rep.RevokedDate);
        Assert.Contains("Power of attorney expired", rep.Notes);
    }

    [Fact]
    public void Revoke_WithDateBeforeAppointed_ThrowsArgumentException()
    {
        var appointed = DateTime.UtcNow;
        var rep = new BusinessRepresentative(
            Guid.NewGuid(),
            "Joao Pinto",
            "TL-ID-999888",
            "Director",
            appointed);

        Assert.Throws<ArgumentException>(() => rep.Revoke(appointed.AddDays(-1)));
    }
}

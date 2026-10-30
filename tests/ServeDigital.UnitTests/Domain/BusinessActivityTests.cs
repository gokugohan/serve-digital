using ServeDigital.Domain.Registry;
using Xunit;

namespace ServeDigital.UnitTests.Domain;

public class BusinessActivityTests
{
    [Fact]
    public void Create_WithValidParameters_SetsPropertiesCorrectly()
    {
        var recordId = Guid.NewGuid();
        var economicActivityId = Guid.NewGuid();
        var activity = new BusinessActivity(
            recordId,
            economicActivityId,
            "47111",
            "Retail sale in non-specialized stores",
            isPrimary: true,
            startDate: DateTime.UtcNow);

        Assert.NotEqual(Guid.Empty, activity.Id);
        Assert.Equal(recordId, activity.BusinessRecordId);
        Assert.Equal(economicActivityId, activity.EconomicActivityId);
        Assert.Equal("47111", activity.ActivityCode);
        Assert.Equal("Retail sale in non-specialized stores", activity.Description);
        Assert.True(activity.IsPrimary);
        Assert.True(activity.IsActive);
        Assert.Null(activity.EndDate);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyActivityCode_ThrowsArgumentException(string code)
    {
        Assert.Throws<ArgumentException>(() => new BusinessActivity(
            Guid.NewGuid(),
            Guid.NewGuid(),
            code,
            "Description",
            isPrimary: false,
            startDate: DateTime.UtcNow));
    }

    [Fact]
    public void EndActivity_WithValidDate_MarksActivityEnded()
    {
        var start = DateTime.UtcNow.AddYears(-1);
        var activity = new BusinessActivity(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "47111",
            "Retail",
            isPrimary: true,
            startDate: start);

        var end = DateTime.UtcNow;
        activity.EndActivity(end);

        Assert.Equal(end, activity.EndDate);
    }

    [Fact]
    public void EndActivity_WithDateBeforeStart_ThrowsArgumentException()
    {
        var start = DateTime.UtcNow;
        var activity = new BusinessActivity(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "47111",
            "Retail",
            isPrimary: true,
            startDate: start);

        Assert.Throws<ArgumentException>(() => activity.EndActivity(start.AddDays(-1)));
    }
}

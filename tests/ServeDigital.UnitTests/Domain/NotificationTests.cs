using ServeDigital.Domain.Notifications;

namespace ServeDigital.UnitTests.Domain;

public class NotificationTests
{
    private static readonly Guid TestRecipientId = Guid.NewGuid();

    [Fact]
    public void Create_WithValidInputs_InitializesAsUnread()
    {
        var notification = new Notification(
            TestRecipientId,
            "Case Assigned",
            "You have been assigned Case CASE-20261021-ABCD.",
            NotificationType.Information,
            relatedEntityType: "RegistrationCase",
            relatedEntityId: "1234");

        Assert.NotEqual(Guid.Empty, notification.Id);
        Assert.Equal(TestRecipientId, notification.RecipientUserId);
        Assert.Equal("Case Assigned", notification.Title);
        Assert.Equal("You have been assigned Case CASE-20261021-ABCD.", notification.Message);
        Assert.Equal(NotificationType.Information, notification.Type);
        Assert.False(notification.IsRead);
        Assert.Null(notification.ReadAtUtc);
        Assert.Equal("RegistrationCase", notification.RelatedEntityType);
        Assert.Equal("1234", notification.RelatedEntityId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithEmptyTitle_ThrowsArgumentException(string? invalidTitle)
    {
        Assert.Throws<ArgumentException>(() =>
            new Notification(TestRecipientId, invalidTitle!, "Some message"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithEmptyMessage_ThrowsArgumentException(string? invalidMessage)
    {
        Assert.Throws<ArgumentException>(() =>
            new Notification(TestRecipientId, "Valid Title", invalidMessage!));
    }

    [Fact]
    public void MarkAsRead_SetsIsReadTrueAndRecordsTimestamp()
    {
        var notification = new Notification(TestRecipientId, "Action Needed", "Correction required", NotificationType.ActionRequired);

        var now = DateTime.UtcNow;
        notification.MarkAsRead(now);

        Assert.True(notification.IsRead);
        Assert.Equal(now, notification.ReadAtUtc);
    }
}

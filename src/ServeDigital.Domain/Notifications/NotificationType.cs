namespace ServeDigital.Domain.Notifications;

/// <summary>
/// Urgency classification for in-application notifications.
/// </summary>
public enum NotificationType
{
    /// <summary>General informational update (e.g. status change, assignment).</summary>
    Information = 1,

    /// <summary>Warning or cautionary operational notice.</summary>
    Warning = 2,

    /// <summary>Direct action required by the recipient (e.g. correction request).</summary>
    ActionRequired = 3,
}

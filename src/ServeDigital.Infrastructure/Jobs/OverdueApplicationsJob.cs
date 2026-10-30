using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Notifications;
using ServeDigital.Infrastructure.Persistence;

namespace ServeDigital.Infrastructure.Jobs;

/// <summary>
/// Alerts staff, once per deadline, when an application SERVE holds passes the legal processing limit:
/// the assigned officer, or every active supervisor when nobody is assigned. Runs hourly via Hangfire.
/// </summary>
public sealed class OverdueApplicationsJob
{
    public const string JobId = "overdue-applications";

    private readonly ApplicationDbContext _db;
    private readonly INotificationService _notifications;

    public OverdueApplicationsJob(ApplicationDbContext db, INotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    /// <summary>Returns the number of applications newly flagged as overdue.</summary>
    public async Task<int> RunAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var withServe = RegistrationCase.WithServeStatuses;
        var overdue = await _db.RegistrationCases
            .Where(c => withServe.Contains(c.Status) && c.CollectionDueAtUtc < now && c.OverdueNotifiedAtUtc == null)
            .ToListAsync(cancellationToken);
        if (overdue.Count == 0) return 0;

        var supervisors = await (
                from userRole in _db.UserRoles
                join role in _db.Roles on userRole.RoleId equals role.Id
                join user in _db.Users on userRole.UserId equals user.Id
                where role.Name == "Supervisor" && user.IsActive
                select user.Id)
            .ToListAsync(cancellationToken);

        foreach (var registrationCase in overdue)
        {
            var recipients = registrationCase.AssignedToUserId is { } officer ? [officer] : supervisors;
            foreach (var recipient in recipients)
            {
                await _notifications.SendAsync(
                    recipient,
                    "Application overdue",
                    $"{registrationCase.CaseReference} ({registrationCase.LegalName}) passed its processing deadline of {registrationCase.CollectionDueAtUtc:d MMM yyyy}.",
                    NotificationType.ActionRequired,
                    "RegistrationCase",
                    registrationCase.Id.ToString(),
                    cancellationToken);
            }
            registrationCase.MarkOverdueNotified(now);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return overdue.Count;
    }
}

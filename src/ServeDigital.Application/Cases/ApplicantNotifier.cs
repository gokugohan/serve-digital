using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Notifications;

namespace ServeDigital.Application.Cases;

/// <summary>
/// Tells the people behind an application what happened to it. That is whoever started it: the applicant
/// online, or the officer who captured it at the counter, who then contacts the applicant. When staff file a
/// change to a business, the owner who registered it online is told as well.
/// </summary>
public sealed class ApplicantNotifier
{
    private readonly IApplicationDbContext _db;
    private readonly INotificationService _notifications;

    public ApplicantNotifier(IApplicationDbContext db, INotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public async Task SubmittedAsync(RegistrationCase c, CancellationToken cancellationToken)
    {
        // A receipt for the owner; staff who submit do not need one for their own action
        var owner = await OwnerAsync(c, cancellationToken);
        if (owner is null) return;
        await SendAsync(c, owner.Value, "Application received",
            $"{Name(c)} has been received. Your receipt number is {c.ReceiptNumber}; the outcome is due by {c.CollectionDueAtUtc:d MMM yyyy}.",
            NotificationType.Information, cancellationToken);
    }

    public Task UnderReviewAsync(RegistrationCase c, Guid actorUserId, CancellationToken cancellationToken) =>
        SendToAllAsync(c, actorUserId, "Application under review",
            $"{Name(c)} is complete and is now being reviewed.",
            NotificationType.Information, cancellationToken);

    /// <summary>Only whoever started the application can correct it, so only they are asked to.</summary>
    public async Task ReturnedAsync(RegistrationCase c, string instructions, Guid actorUserId, CancellationToken cancellationToken)
    {
        if (c.ApplicantId == actorUserId) return;
        await SendAsync(c, c.ApplicantId, "Application needs correction",
            $"{Name(c)} was returned for correction: {Clip(instructions)}{CounterContact(c)}",
            NotificationType.ActionRequired, cancellationToken);
    }

    public Task DecidedAsync(RegistrationCase c, DecisionOutcome outcome, string reasons, Guid actorUserId, CancellationToken cancellationToken)
    {
        var approved = outcome == DecisionOutcome.Approved;
        var next = !approved ? $" Reasons: {Clip(reasons)}"
            : c.CaseType == CaseType.NewRegistration
                ? " The certificate can be collected at a SERVE office, where the declaration of commencement is signed."
                : " The business register has been updated.";
        return SendToAllAsync(c, actorUserId,
            approved ? "Application approved" : "Application not approved",
            $"{Name(c)} was {(approved ? "approved" : "not approved")}.{next}{CounterContact(c)}",
            approved ? NotificationType.Information : NotificationType.Warning,
            cancellationToken);
    }

    private async Task SendToAllAsync(
        RegistrationCase c, Guid actorUserId, string title, string message, NotificationType type, CancellationToken cancellationToken)
    {
        var owner = await OwnerAsync(c, cancellationToken);
        foreach (var recipient in new[] { c.ApplicantId, owner ?? c.ApplicantId }.Distinct().Where(r => r != actorUserId))
            await SendAsync(c, recipient, title, message, type, cancellationToken);
    }

    private Task SendAsync(
        RegistrationCase c, Guid recipient, string title, string message, NotificationType type, CancellationToken cancellationToken)
    {
        // Owners cannot open an application that staff filed, so theirs points at the business
        var opensApplication = recipient == c.ApplicantId;
        return _notifications.SendAsync(
            recipient, title, message, type,
            opensApplication ? "RegistrationCase" : "BusinessRecord",
            (opensApplication ? c.Id : c.BusinessRecordId!.Value).ToString(),
            cancellationToken);
    }

    /// <summary>The applicant's account, when the business was registered online.</summary>
    private async Task<Guid?> OwnerAsync(RegistrationCase c, CancellationToken cancellationToken)
    {
        if (c.CaseType == CaseType.NewRegistration)
            return c.IntakeChannel == IntakeChannel.Online ? c.ApplicantId : null;

        return await _db.RegistrationCases
            .Where(r => r.BusinessRecordId == c.BusinessRecordId &&
                        r.CaseType == CaseType.NewRegistration &&
                        r.IntakeChannel == IntakeChannel.Online)
            .Select(r => (Guid?)r.ApplicantId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Notifications hold 2,000 characters; the application itself shows the full text.</summary>
    private static string Clip(string text) => text.Trim() is { Length: > 1200 } t ? $"{t[..1200]}…" : text.Trim();

    private static string Name(RegistrationCase c) => $"{c.CaseReference} ({c.LegalName})";

    private static string CounterContact(RegistrationCase c) =>
        c is { IntakeChannel: IntakeChannel.Counter, Applicant: { } a }
            ? $" Contact the applicant: {string.Join(", ", new[] { a.FullName, a.PhoneNumber, a.Email }.Where(v => !string.IsNullOrWhiteSpace(v)))}."
            : "";
}

using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.Registry;

/// <summary>
/// Immutable audit history record tracking material changes to a <see cref="BusinessRecord"/>.
/// Captures field-level changes (e.g. LegalName, BusinessType, Status) with user and timestamp.
/// </summary>
public sealed class BusinessRecordHistory : Entity
{
    public Guid BusinessRecordId { get; private set; }
    public string FieldName { get; private set; } = string.Empty;
    public string? OldValue { get; private set; }
    public string? NewValue { get; private set; }
    public Guid ChangedByUserId { get; private set; }
    public DateTime ChangedAtUtc { get; private set; }
    public string? ChangeReason { get; private set; }

    private BusinessRecordHistory() { } // EF Core

    /// <summary>Long values, such as a list of many activities, are shortened rather than refused.</summary>
    private static string? Clip(string? value) => value is { Length: > 500 } ? $"{value[..499]}…" : value;

    public BusinessRecordHistory(
        Guid businessRecordId,
        string fieldName,
        string? oldValue,
        string? newValue,
        Guid changedByUserId,
        string? changeReason = null,
        DateTime? changedAtUtc = null)
    {
        if (string.IsNullOrWhiteSpace(fieldName))
            throw new ArgumentException("Field name must not be empty.", nameof(fieldName));

        Id = Guid.NewGuid();
        BusinessRecordId = businessRecordId;
        FieldName = fieldName.Trim();
        OldValue = Clip(oldValue);
        NewValue = Clip(newValue);
        ChangedByUserId = changedByUserId;
        ChangedAtUtc = changedAtUtc ?? DateTime.UtcNow;
        ChangeReason = changeReason?.Trim();
    }
}

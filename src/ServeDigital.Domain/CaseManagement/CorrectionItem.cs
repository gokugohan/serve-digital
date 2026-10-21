using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.CaseManagement;

/// <summary>
/// An individual deficiency or missing item requested for correction.
/// </summary>
public sealed class CorrectionItem : Entity
{
    public Guid CorrectionRequestId { get; private set; }
    public string FieldOrDocument { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public CorrectionItemStatus Status { get; private set; }

    private CorrectionItem() { } // EF Core

    public CorrectionItem(
        Guid correctionRequestId,
        string fieldOrDocument,
        string description)
    {
        if (string.IsNullOrWhiteSpace(fieldOrDocument))
            throw new ArgumentException("Deficiency field or document must not be empty.", nameof(fieldOrDocument));
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Deficiency description must not be empty.", nameof(description));

        Id = Guid.NewGuid();
        CorrectionRequestId = correctionRequestId;
        FieldOrDocument = fieldOrDocument.Trim();
        Description = description.Trim();
        Status = CorrectionItemStatus.Pending;
    }

    public void MarkResolved()
    {
        Status = CorrectionItemStatus.Resolved;
    }
}

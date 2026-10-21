using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.CaseManagement;

/// <summary>
/// A formal request issued to an applicant to correct deficiencies or supply missing documents.
/// Enforces Doc 05 FR-017 and Doc 06 Section 7.1.
/// </summary>
public sealed class CorrectionRequest : Entity
{
    private readonly List<CorrectionItem> _items = [];

    public Guid CaseId { get; private set; }
    public Guid RequestedByUserId { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public string Instructions { get; private set; } = string.Empty;
    public IReadOnlyCollection<CorrectionItem> Items => _items.AsReadOnly();

    private CorrectionRequest() { } // EF Core

    public CorrectionRequest(
        Guid caseId,
        Guid requestedByUserId,
        string instructions)
    {
        if (string.IsNullOrWhiteSpace(instructions))
            throw new ArgumentException("Correction instructions must not be empty.", nameof(instructions));

        Id = Guid.NewGuid();
        CaseId = caseId;
        RequestedByUserId = requestedByUserId;
        RequestedAtUtc = DateTime.UtcNow;
        Instructions = instructions.Trim();
    }

    public void AddItem(string fieldOrDocument, string description)
    {
        _items.Add(new CorrectionItem(Id, fieldOrDocument, description));
    }
}

using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using System.Text;

namespace ServeDigital.Infrastructure.Documents;

/// <summary>
/// Generates provisional registration summary receipts.
/// Enforces Doc 05 FR-034, FR-035 and Doc 07 §12.
/// Includes mandatory non-official disclaimer to preserve institutional boundaries.
/// </summary>
public sealed class ProvisionalDocumentGeneratorService : IDocumentGeneratorService
{
    private readonly IApplicationDbContext _db;

    public ProvisionalDocumentGeneratorService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<GeneratedDocumentResult> GenerateCaseSummaryAsync(
        Guid caseId,
        CancellationToken cancellationToken = default)
    {
        var registrationCase = await _db.RegistrationCases
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == caseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Registration case '{caseId}' was not found.");

        var decision = await _db.DecisionRecords
            .AsNoTracking()
            .Where(d => d.CaseId == caseId)
            .OrderByDescending(d => d.DecidedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("================================================================================");
        sb.AppendLine("                  SERVE DIGITAL — CASE SUMMARY DOCUMENT                         ");
        sb.AppendLine("================================================================================");
        sb.AppendLine("NOTICE / AVISU / AVISO:");
        sb.AppendLine("PROVISIONAL EVALUATION DOCUMENT — NON-OFFICIAL CASE SUMMARY.");
        sb.AppendLine("NOT AN OFFICIAL REGISTRATION CERTIFICATE / NAO CONSTITUI CERTIDAO OFICIAL DEFINITIVA.");
        sb.AppendLine("This document was generated for demonstration, testing, and operational review.");
        sb.AppendLine("It has no legal standing without authoritative approval from SERVE, I.P.");
        sb.AppendLine("================================================================================");
        sb.AppendLine();
        sb.AppendLine($"Generated At (UTC):     {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine($"Case Reference:         {registrationCase.CaseReference}");
        sb.AppendLine($"Case ID:                {registrationCase.Id}");
        sb.AppendLine($"Legal Name:             {registrationCase.LegalName}");
        sb.AppendLine($"Business Type:          {registrationCase.BusinessType}");
        sb.AppendLine($"Current Status:         {registrationCase.Status}");
        sb.AppendLine($"Applicant ID:           {registrationCase.ApplicantId}");
        sb.AppendLine($"Assigned Officer:       {registrationCase.AssignedToUserId?.ToString() ?? "Unassigned"}");
        sb.AppendLine($"Created At:             {registrationCase.CreatedAtUtc:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine($"Submitted At:           {registrationCase.SubmittedAtUtc?.ToString("yyyy-MM-dd HH:mm:ss") ?? "Not submitted"}");

        if (decision is not null)
        {
            sb.AppendLine();
            sb.AppendLine("--- LATEST ADMINISTRATIVE DECISION ---");
            sb.AppendLine($"Outcome:                {decision.Outcome}");
            sb.AppendLine($"Decided By User:        {decision.DecisionMakerUserId}");
            sb.AppendLine($"Decided At:             {decision.DecidedAtUtc:yyyy-MM-dd HH:mm:ss} UTC");
            sb.AppendLine($"Decision Reasons:       {decision.Reasons}");
        }

        sb.AppendLine();
        sb.AppendLine("================================================================================");
        sb.AppendLine("End of Document / Fim do Documento");

        var contentBytes = Encoding.UTF8.GetBytes(sb.ToString());
        var fileName = $"{registrationCase.CaseReference}_Summary.txt";

        return new GeneratedDocumentResult(fileName, "text/plain; charset=utf-8", contentBytes);
    }
}

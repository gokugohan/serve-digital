using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using System.Text;

namespace ServeDigital.Application.Reporting.Queries.ExportCaseReport;

public sealed class ExportCaseReportHandler
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public ExportCaseReportHandler(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<ExportCaseReportResult> HandleAsync(
        ExportCaseReportQuery query,
        CancellationToken cancellationToken = default)
    {
        var dbQuery = _db.RegistrationCases.AsNoTracking().AsQueryable();

        if (query.FromDateUtc.HasValue)
            dbQuery = dbQuery.Where(c => c.CreatedAtUtc >= query.FromDateUtc.Value);

        if (query.ToDateUtc.HasValue)
            dbQuery = dbQuery.Where(c => c.CreatedAtUtc <= query.ToDateUtc.Value);

        if (query.Status.HasValue)
            dbQuery = dbQuery.Where(c => c.Status == query.Status.Value);

        if (query.CaseType.HasValue)
            dbQuery = dbQuery.Where(c => c.CaseType == query.CaseType.Value);

        var cases = await dbQuery
            .OrderByDescending(c => c.CreatedAtUtc)
            .Take(1000)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        // Header
        sb.AppendLine("CaseReference,LegalName,BusinessType,CaseType,Status,ApplicantId,AssignedToUserId,CreatedAtUtc,SubmittedAtUtc,BusinessRecordId");

        foreach (var c in cases)
        {
            var legalNameEscaped = CsvText(c.LegalName);
            var assigned = c.AssignedToUserId?.ToString() ?? "";
            var submitted = c.SubmittedAtUtc?.ToString("yyyy-MM-dd HH:mm:ss") ?? "";
            var businessRecord = c.BusinessRecordId?.ToString() ?? "";

            sb.AppendLine($"{c.CaseReference},{legalNameEscaped},{c.BusinessType},{c.CaseType},{c.Status},{c.ApplicantId},{assigned},{c.CreatedAtUtc:yyyy-MM-dd HH:mm:ss},{submitted},{businessRecord}");
        }

        // Record AuditEvent for controlled data export (Doc 05 FR-040)
        await _audit.RecordAsync(
            actionType: "Report.Exported",
            targetEntityType: "RegistrationCaseReport",
            targetEntityId: "cases-summary",
            actorUserId: query.ActorUserId,
            detail: $"Exported {cases.Count} cases to CSV. Status={query.Status}; CaseType={query.CaseType}",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        var fileName = $"cases_report_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";

        return new ExportCaseReportResult(fileName, "text/csv; charset=utf-8", bytes);
    }

    private static readonly char[] FormulaPrefixes = ['=', '+', '-', '@', '\t', '\r'];

    /// <summary>
    /// Quotes a free-text CSV cell and neutralises spreadsheet formulas (CSV injection): a value
    /// starting with = + - @ tab or carriage return is prefixed with an apostrophe so it is shown
    /// as text, not executed, when the export is opened in a spreadsheet.
    /// </summary>
    internal static string CsvText(string value)
    {
        var safe = value.Length > 0 && FormulaPrefixes.Contains(value[0]) ? "'" + value : value;
        return $"\"{safe.Replace("\"", "\"\"")}\"";
    }
}

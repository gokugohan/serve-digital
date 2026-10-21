using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Application.Reporting.Queries.ExportCaseReport;

public sealed record ExportCaseReportQuery(
    Guid ActorUserId,
    DateTime? FromDateUtc = null,
    DateTime? ToDateUtc = null,
    CaseStatus? Status = null,
    CaseType? CaseType = null);

public sealed record ExportCaseReportResult(
    string FileName,
    string ContentType,
    byte[] Content);

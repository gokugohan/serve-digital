using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Reporting.Queries.GetCaseReport;

public sealed record GetCaseReportQuery(
    DateTime? FromDateUtc = null,
    DateTime? ToDateUtc = null,
    CaseStatus? Status = null,
    CaseType? CaseType = null,
    int Page = 1,
    int PageSize = 50);

public sealed record CaseReportItemDto(
    Guid Id,
    string CaseReference,
    string CaseType,
    string Status,
    string LegalName,
    string BusinessType,
    Guid ApplicantId,
    Guid? AssignedToUserId,
    DateTime CreatedAtUtc,
    DateTime? SubmittedAtUtc,
    Guid? BusinessRecordId,
    DateTime? DueAtUtc,
    DateTime? DecidedAtUtc,
    string? DeadlineState);

public sealed record CaseReportResult(
    IReadOnlyList<CaseReportItemDto> Items,
    int TotalCount,
    int Page,
    int PageSize);

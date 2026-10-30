using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Cases.Queries.GetCases;

public sealed record GetCasesQuery(
    IReadOnlyCollection<CaseStatus>? Statuses = null,
    Guid? ApplicantId = null,
    Guid? AssignedToUserId = null,
    int Page = 1,
    int PageSize = 25,
    string? SearchTerm = null,
    bool OverdueOnly = false);

public sealed record CaseSummaryDto(
    Guid Id,
    string CaseReference,
    string CaseType,
    string Status,
    string LegalName,
    string BusinessType,
    Guid ApplicantId,
    Guid? AssignedToUserId,
    Guid? BusinessRecordId,
    DateTime CreatedAtUtc,
    DateTime? SubmittedAtUtc,
    DateTime? DueAtUtc,
    string? DeadlineState);

public sealed record GetCasesResult(
    IReadOnlyList<CaseSummaryDto> Items,
    int TotalCount,
    int Page,
    int PageSize);

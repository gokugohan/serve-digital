using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.BusinessRecords.Queries.GetBusinessRecords;

/// <summary>Query to list business records, with optional status filter and pagination.</summary>
/// <param name="Status">Optional status filter. Null returns all statuses.</param>
/// <param name="Page">1-based page number.</param>
/// <param name="PageSize">Number of records per page (max 100).</param>
public sealed record GetBusinessRecordsQuery(
    BusinessStatus? Status = null,
    int Page = 1,
    int PageSize = 25,
    string? SearchTerm = null,
    string? BusinessNumber = null);

/// <summary>A single row in the paginated business record listing.</summary>
public sealed record BusinessRecordSummary(
    Guid Id,
    string? BusinessNumber,
    string LegalName,
    string BusinessType,
    string Status,
    DateTime CreatedAtUtc);

/// <summary>Paginated result of a <see cref="GetBusinessRecordsQuery"/>.</summary>
public sealed record GetBusinessRecordsResult(
    IReadOnlyList<BusinessRecordSummary> Items,
    int TotalCount,
    int Page,
    int PageSize);

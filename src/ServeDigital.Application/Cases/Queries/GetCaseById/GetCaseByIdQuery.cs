using ServeDigital.Application.Cases;

namespace ServeDigital.Application.Cases.Queries.GetCaseById;

public sealed record GetCaseByIdQuery(Guid Id);

public sealed record CaseDetailDto(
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
    DateTime UpdatedAtUtc,
    IReadOnlyList<CaseStatusHistoryDto> StatusHistory,
    IReadOnlyList<CaseAssignmentDto> Assignments,
    IReadOnlyList<CompletenessReviewDto> CompletenessReviews,
    IReadOnlyList<CorrectionRequestDto> CorrectionRequests,
    IReadOnlyList<ReviewRecordDto> Reviews,
    IReadOnlyList<DecisionRecordDto> Decisions,
    string IntakeChannel,
    ApplicationDetailsDto Application);

public sealed record CaseStatusHistoryDto(
    Guid Id,
    string FromStatus,
    string ToStatus,
    Guid ChangedByUserId,
    DateTime ChangedAtUtc,
    string? Reason);

public sealed record CaseAssignmentDto(
    Guid Id,
    Guid AssignedToUserId,
    Guid AssignedByUserId,
    DateTime AssignedAtUtc,
    string? Notes);

public sealed record CompletenessReviewDto(
    Guid Id,
    Guid ReviewerUserId,
    DateTime ReviewedAtUtc,
    string Outcome,
    string? Notes);

public sealed record CorrectionItemDto(
    Guid Id,
    string FieldOrDocument,
    string Description,
    string Status);

public sealed record CorrectionRequestDto(
    Guid Id,
    Guid RequestedByUserId,
    DateTime RequestedAtUtc,
    string Instructions,
    IReadOnlyList<CorrectionItemDto> Items);

public sealed record ReviewRecordDto(
    Guid Id,
    Guid ReviewerUserId,
    DateTime ReviewedAtUtc,
    string Findings,
    string? Recommendation);

public sealed record DecisionRecordDto(
    Guid Id,
    Guid DecisionMakerUserId,
    DateTime DecidedAtUtc,
    string Outcome,
    string Reasons);

namespace ServeDigital.Application.Cases.Commands.RecordReview;

public sealed record RecordReviewCommand(
    Guid CaseId,
    string Findings,
    string? Recommendation,
    Guid OfficerUserId);

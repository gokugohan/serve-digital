using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Application.Cases.Commands.ReviewCompleteness;

public sealed record ReviewCompletenessCommand(
    Guid CaseId,
    CompletenessOutcome Outcome,
    Guid OfficerUserId,
    string? Notes = null);

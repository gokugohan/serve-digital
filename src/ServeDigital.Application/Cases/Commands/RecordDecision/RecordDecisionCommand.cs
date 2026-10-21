using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Application.Cases.Commands.RecordDecision;

public sealed record RecordDecisionCommand(
    Guid CaseId,
    DecisionOutcome Outcome,
    string Reasons,
    Guid DecisionMakerUserId);

public sealed record RecordDecisionResult(
    Guid CaseId,
    DecisionOutcome Outcome,
    Guid? BusinessRecordId,
    string? BusinessNumber);

namespace ServeDigital.Application.Cases.Commands.SubmitCase;

public sealed record SubmitCaseCommand(
    Guid CaseId,
    Guid ActorUserId);

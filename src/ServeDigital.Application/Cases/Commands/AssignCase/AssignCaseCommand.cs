namespace ServeDigital.Application.Cases.Commands.AssignCase;

public sealed record AssignCaseCommand(
    Guid CaseId,
    Guid OfficerUserId,
    Guid AssignedByUserId,
    string? Notes = null);

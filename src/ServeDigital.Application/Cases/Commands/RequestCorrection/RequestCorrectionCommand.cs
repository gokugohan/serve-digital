namespace ServeDigital.Application.Cases.Commands.RequestCorrection;

public sealed record CorrectionItemInput(
    string FieldOrDocument,
    string Description);

public sealed record RequestCorrectionCommand(
    Guid CaseId,
    string Instructions,
    List<CorrectionItemInput> Items,
    Guid OfficerUserId);

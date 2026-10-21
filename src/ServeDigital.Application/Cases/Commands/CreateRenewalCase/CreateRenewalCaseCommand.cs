using ServeDigital.Application.Cases.Commands.CreateCase;

namespace ServeDigital.Application.Cases.Commands.CreateRenewalCase;

public sealed record CreateRenewalCaseCommand(
    Guid BusinessRecordId,
    Guid ApplicantId,
    string? Notes = null);

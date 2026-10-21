using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Cases.Commands.CreateCase;

public sealed record CreateCaseCommand(
    string LegalName,
    BusinessType BusinessType,
    Guid ApplicantId);

public sealed record CreateCaseResult(
    Guid Id,
    string CaseReference);

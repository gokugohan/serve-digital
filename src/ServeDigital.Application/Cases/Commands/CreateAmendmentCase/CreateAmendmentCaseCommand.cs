using ServeDigital.Application.Cases.Commands.CreateCase;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Cases.Commands.CreateAmendmentCase;

public sealed record CreateAmendmentCaseCommand(
    Guid BusinessRecordId,
    string ProposedLegalName,
    BusinessType ProposedBusinessType,
    Guid ApplicantId,
    string ChangeReason,
    AddressInput? NewAddress = null,
    decimal? NewShareCapital = null,
    IReadOnlyList<ContributionInput>? NewContributions = null);

using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.BusinessRecords.Commands.CreateBusinessRecord;

/// <summary>
/// Command to create a new <see cref="Domain.Registry.BusinessRecord"/> in Draft status.
/// </summary>
/// <param name="LegalName">The validated legal name of the business. Required; max 200 characters.</param>
/// <param name="BusinessType">The provisional legal-form classification.</param>
/// <param name="CreatedByUserId">The authenticated user submitting the request.</param>
public sealed record CreateBusinessRecordCommand(
    string LegalName,
    BusinessType BusinessType,
    Guid CreatedByUserId);

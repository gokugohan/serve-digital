using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.BusinessRecords;

/// <summary>
/// The register changes through applications, which a second officer decides (Doc 05 FR-004). Staff may only
/// edit a record directly while it is being set up (Draft), and only to fill in what its approved
/// registration did not capture: older online applications held just a name and a business type.
/// </summary>
public static class DirectEditRules
{
    public static async Task<bool> ActivitiesAllowedAsync(IApplicationDbContext db, BusinessRecord record, CancellationToken cancellationToken) =>
        record.Status == BusinessStatus.Draft &&
        !await Registrations(db, record).AnyAsync(c => c.ProposedActivities.Any(), cancellationToken);

    public static async Task<bool> PeopleAllowedAsync(IApplicationDbContext db, BusinessRecord record, CancellationToken cancellationToken) =>
        record.Status == BusinessStatus.Draft &&
        !await Registrations(db, record).AnyAsync(c => c.ProposedPeople.Any(), cancellationToken);

    public static async Task EnsureActivitiesAsync(IApplicationDbContext db, BusinessRecord record, CancellationToken cancellationToken)
    {
        if (!await ActivitiesAllowedAsync(db, record, cancellationToken))
            throw new InvalidOperationException(
                "Activities of a registered business are changed through an application. Request a change to the register instead.");
    }

    public static async Task EnsurePeopleAsync(IApplicationDbContext db, BusinessRecord record, CancellationToken cancellationToken)
    {
        if (!await PeopleAllowedAsync(db, record, cancellationToken))
            throw new InvalidOperationException(
                "Owners and representatives of a registered business are changed through an application. Request a change to the register instead.");
    }

    /// <summary>The legal name and legal form, which every approved registration decides.</summary>
    public static async Task EnsureIdentityAsync(IApplicationDbContext db, BusinessRecord record, CancellationToken cancellationToken)
    {
        if (record.Status != BusinessStatus.Draft || await Registrations(db, record).AnyAsync(cancellationToken))
            throw new InvalidOperationException(
                "The name and legal form of a registered business are changed through an amendment application.");
    }

    private static IQueryable<RegistrationCase> Registrations(IApplicationDbContext db, BusinessRecord record) =>
        db.RegistrationCases.Where(c => c.BusinessRecordId == record.Id && c.CaseType == CaseType.NewRegistration);
}

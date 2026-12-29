using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.UnitTests.Domain;

internal static class TestApplications
{
    /// <summary>Gives a draft registration everything it needs to be submitted.</summary>
    public static void FillIn(RegistrationCase c)
    {
        var owners = c.BusinessType switch
        {
            BusinessType.SoleTrader or BusinessType.ForeignBranch => new decimal?[] { null },
            BusinessType.LimitedLiabilityCompany => [6000m, 4000m],
            _ => [10000m],
        };
        c.UpdateApplication(
            c.LegalName,
            c.BusinessType,
            new ApplicantDetails("Ana Pereira", "NationalId", "999", "+670 7700 0000", null, ApplicantCapacity.Owner),
            new BusinessAddress("Dili", null, null, "Rua 1"),
            [new ProposedActivity(Guid.NewGuid(), "5611", "Restaurant", isPrimary: true)],
            owners.Select((amount, i) => new ProposedPerson($"Owner {i + 1}", $"999{i}", "Owner", null, amount)),
            c.ApplicantId,
            owners[0] is null ? null : owners.Sum());
    }
}

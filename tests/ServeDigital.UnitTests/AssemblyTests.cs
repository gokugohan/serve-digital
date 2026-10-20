namespace ServeDigital.UnitTests;

/// <summary>
/// Placeholder unit tests for M1. Domain tests will be added in M2.
/// Verifies the Domain and Application layer assemblies load correctly.
/// </summary>
public class AssemblyTests
{
    [Fact]
    public void Domain_Assembly_Loads()
    {
        var marker = typeof(Domain.DomainAssemblyMarker);
        Assert.NotNull(marker);
    }

    [Fact]
    public void Application_Assembly_Loads()
    {
        var marker = typeof(Application.ApplicationAssemblyMarker);
        Assert.NotNull(marker);
    }
}

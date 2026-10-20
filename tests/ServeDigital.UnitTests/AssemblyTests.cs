namespace ServeDigital.UnitTests;

/// <summary>
/// Verifies the Domain and Application layer assemblies load correctly.
/// </summary>
public class AssemblyTests
{
    [Fact]
    public void Domain_Assembly_Loads()
    {
        var marker = typeof(global::ServeDigital.Domain.DomainAssemblyMarker);
        Assert.NotNull(marker);
    }

    [Fact]
    public void Application_Assembly_Loads()
    {
        var marker = typeof(global::ServeDigital.Application.ApplicationAssemblyMarker);
        Assert.NotNull(marker);
    }
}

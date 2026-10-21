namespace ServeDigital.Application.Common.Interfaces;

/// <summary>
/// Service interface for generating unique, collision-resistant case references
/// following the provisional pattern CASE-YYYYMMDD-XXXX.
/// </summary>
public interface ICaseReferenceGenerator
{
    string GenerateReference();
}

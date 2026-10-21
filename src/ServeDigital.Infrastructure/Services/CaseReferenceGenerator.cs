using ServeDigital.Application.Common.Interfaces;
using System.Security.Cryptography;

namespace ServeDigital.Infrastructure.Services;

/// <summary>
/// Generates provisional case reference numbers in the format CASE-YYYYMMDD-XXXX.
/// Uses cryptographic random characters to minimize collision risk.
/// </summary>
public sealed class CaseReferenceGenerator : ICaseReferenceGenerator
{
    private static readonly char[] AllowedChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789".ToCharArray();

    public string GenerateReference()
    {
        var datePrefix = DateTime.UtcNow.ToString("yyyyMMdd");
        var randomSuffix = RandomNumberGenerator.GetString(AllowedChars, 4);
        return $"CASE-{datePrefix}-{randomSuffix}";
    }
}

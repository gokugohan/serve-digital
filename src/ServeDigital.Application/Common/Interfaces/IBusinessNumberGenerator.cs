namespace ServeDigital.Application.Common.Interfaces;

/// <summary>
/// Issues the registry's official numbers. Each call returns a number never issued before.
/// </summary>
public interface IBusinessNumberGenerator
{
    /// <summary>Número Único da Empresa (NUE): the unique business number used with the public administration.</summary>
    Task<string> NextAsync(CancellationToken cancellationToken = default);

    /// <summary>Number of a Certificate of Admissibility (CAF) for a reserved business name.</summary>
    Task<string> NextNameCertificateAsync(CancellationToken cancellationToken = default);

    /// <summary>Number of the receipt issued for a complete submission.</summary>
    Task<string> NextReceiptAsync(CancellationToken cancellationToken = default);
}

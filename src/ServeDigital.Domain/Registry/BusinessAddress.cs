using ServeDigital.Domain.Common;

namespace ServeDigital.Domain.Registry;

/// <summary>A registered business address using Timor-Leste administrative divisions.</summary>
public sealed class BusinessAddress
{
    public string Municipality { get; private set; } = string.Empty;
    public string? AdministrativePost { get; private set; }
    public string? Suco { get; private set; }
    public string StreetAddress { get; private set; } = string.Empty;

    private BusinessAddress() { } // EF Core

    public BusinessAddress(string municipality, string? administrativePost, string? suco, string streetAddress)
    {
        Municipality = Guard.Required(municipality, nameof(municipality), 100);
        AdministrativePost = Guard.Optional(administrativePost, nameof(administrativePost), 100);
        Suco = Guard.Optional(suco, nameof(suco), 100);
        StreetAddress = Guard.Required(streetAddress, nameof(streetAddress), 300);
    }

    public override string ToString() =>
        string.Join(", ", new[] { StreetAddress, Suco, AdministrativePost, Municipality }.Where(p => !string.IsNullOrEmpty(p)));
}

namespace ServeDigital.Infrastructure.Certificates;

/// <summary>Settings for issued certificates ("Certificates" section of appsettings).</summary>
public sealed class CertificateOptions
{
    public const string SectionName = "Certificates";

    /// <summary>Public verification page the QR code opens, e.g. https://portal.serve.gov.tl/verify; "?nue=" is appended.</summary>
    public string VerificationUrl { get; set; } = "http://localhost:3200/verify";

    /// <summary>Where certificates are issued, as printed on them.</summary>
    public string IssuingOffice { get; set; } = "Dili";

    /// <summary>Name and ID printed under the endorsement signature line, e.g. "Name - ID no. 00000-0". Blank leaves the line for a hand signature.</summary>
    public string? Registrar { get; set; }
}

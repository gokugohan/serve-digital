using ServeDigital.Application.Certificates;

namespace ServeDigital.Application.Common.Interfaces;

/// <summary>
/// Lays out SERVE's certificates as PDF, following the official templates. Each certificate carries
/// a QR code to the public verification page for its business number.
/// </summary>
public interface ICertificateRenderer
{
    byte[] RenderRegistration(RegistrationCertificateData data);

    byte[] RenderEndorsement(EndorsementData data);

    byte[] RenderActivityAuthorization(ActivityAuthorizationData data);

    byte[] RenderFeeReceipt(FeeReceiptData data);
}

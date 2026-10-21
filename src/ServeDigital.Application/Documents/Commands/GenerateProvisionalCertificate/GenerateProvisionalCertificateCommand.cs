namespace ServeDigital.Application.Documents.Commands.GenerateProvisionalCertificate;

public sealed record GenerateProvisionalCertificateCommand(
    Guid CaseId,
    Guid ActorUserId);

public sealed record GenerateProvisionalCertificateResult(
    Guid DocumentId,
    Guid VersionId,
    string FileName,
    long FileSizeBytes);

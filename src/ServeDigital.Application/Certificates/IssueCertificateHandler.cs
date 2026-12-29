using System.Globalization;
using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Documents;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Certificates;

public sealed record IssueRegistrationCertificateCommand(Guid BusinessRecordId, Guid ActorUserId);

public sealed record IssueEndorsementCommand(Guid CaseId, Guid ActorUserId);

public sealed record IssueActivityAuthorizationCommand(Guid BusinessRecordId, Guid ActorUserId);

/// <summary>
/// Issues SERVE's certificates from the registry: renders the PDF, archives it as a document on the
/// business (and on the originating application, so the applicant can download it) and audits the issue.
/// Each issue is a new copy; earlier copies stay in the archive.
/// </summary>
public sealed class IssueCertificateHandler
{
    /// <summary>Changes that SERVE records as an averbamento against the registration.</summary>
    private static readonly CaseType[] EndorsedCaseTypes =
        [CaseType.Amendment, CaseType.ActivityAddition, CaseType.Renewal, CaseType.RegisterChange];

    private static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-PT");

    private readonly IApplicationDbContext _db;
    private readonly ICertificateRenderer _renderer;
    private readonly IDocumentStorageService _storage;
    private readonly IAuditService _audit;

    public IssueCertificateHandler(
        IApplicationDbContext db,
        ICertificateRenderer renderer,
        IDocumentStorageService storage,
        IAuditService audit)
    {
        _db = db;
        _renderer = renderer;
        _storage = storage;
        _audit = audit;
    }

    public async Task<IssuedCertificateResult> HandleAsync(
        IssueRegistrationCertificateCommand command,
        CancellationToken cancellationToken = default)
    {
        var record = await LoadIssuableRecordAsync(command.BusinessRecordId, cancellationToken);
        var origin = await OriginatingCaseAsync(record.Id, cancellationToken);
        var now = DateTime.UtcNow;

        var people = record.Representatives.Where(r => r.IsActive).OrderBy(r => r.AppointedDate).ThenBy(r => r.FullName).ToList();
        CertificatePerson Person(BusinessRepresentative r) => new(
            r.FullName,
            r.IdentificationNumber,
            r.CapitalContribution,
            r.CapitalContribution is { } c && record.ShareCapital is > 0 ? Math.Round(c / record.ShareCapital.Value * 100, 2) : null,
            CertificateText.IdDocument(r.IdentificationType),
            r.PersonalTaxIdentificationNumber);
        bool HasRole(BusinessRepresentative p, params string[] roles) => roles.Contains(p.Role, StringComparer.OrdinalIgnoreCase);
        List<CertificatePerson> WithRoles(params string[] roles) => people.Where(p => HasRole(p, roles)).Select(Person).ToList();

        var owner = record.BusinessType == BusinessType.SoleTrader
            ? people.FirstOrDefault(p => HasRole(p, "Owner")) ?? people.FirstOrDefault()
            : null;

        var data = new RegistrationCertificateData(
            ProcessNumber: origin?.CaseReference ?? "—",
            BusinessNumber: record.BusinessNumber!,
            LegalName: record.LegalName,
            BusinessType: record.BusinessType,
            Address: FormatAddress(record.RegisteredAddress),
            RegisteredOnUtc: record.CreatedAtUtc,
            TaxIdentificationNumber: record.TaxIdentificationNumber,
            ShareCapital: record.ShareCapital,
            Activities: CurrentActivities(record),
            Owner: owner is null ? null : Person(owner),
            // Shareholders are the people holding capital; partners and owners hold it too
            Shareholders: people.Where(p => p.CapitalContribution is > 0 || HasRole(p, "Owner", "Partner", "Shareholder"))
                .OrderByDescending(p => p.CapitalContribution ?? 0).Select(Person).ToList(),
            Administrators: WithRoles("Director", "Manager"),
            LegalRepresentatives: WithRoles("LegalRepresentative"),
            FiscalCouncil: WithRoles("FiscalCouncilMember"),
            Secretaries: WithRoles("Secretary"),
            IssuedOnUtc: now,
            ValidUntilUtc: record.ExpirationDateUtc,
            ObjectClauseArticle: origin?.BusinessParticulars?.ObjectClauseArticle);

        return await ArchiveAsync(
            _renderer.RenderRegistration(data),
            DocumentType.RegistrationCertificate,
            $"Certidão do Registo Comercial — {record.BusinessNumber}",
            $"Certidao-{record.BusinessNumber}-{now:yyyyMMdd-HHmmss}.pdf",
            record,
            origin?.Id,
            command.ActorUserId,
            "Certificate.RegistrationIssued",
            cancellationToken);
    }

    public async Task<IssuedCertificateResult> HandleAsync(
        IssueEndorsementCommand command,
        CancellationToken cancellationToken = default)
    {
        var registrationCase = await _db.RegistrationCases
            .Include(c => c.ProposedActivities)
            .FirstOrDefaultAsync(c => c.Id == command.CaseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Application '{command.CaseId}' was not found.");

        if (!EndorsedCaseTypes.Contains(registrationCase.CaseType))
            throw new InvalidOperationException("Only approved amendments, register changes, activity additions and renewals are endorsed on the registration.");
        if (registrationCase.BusinessRecordId is not { } recordId)
            throw new InvalidOperationException("The application is not linked to a registered business.");

        // Number endorsements in the order their changes were approved, so a reissue keeps its number
        var approvals = await (
                from decision in _db.DecisionRecords
                join c in _db.RegistrationCases on decision.CaseId equals c.Id
                where c.BusinessRecordId == recordId && EndorsedCaseTypes.Contains(c.CaseType) &&
                      decision.Outcome == DecisionOutcome.Approved
                orderby decision.DecidedAtUtc
                select new { c.Id, decision.DecidedAtUtc })
            .ToListAsync(cancellationToken);
        var position = approvals.FindIndex(a => a.Id == registrationCase.Id);
        if (position < 0)
            throw new InvalidOperationException("Only approved changes can be endorsed on the registration.");

        var record = await LoadIssuableRecordAsync(recordId, cancellationToken);
        var data = new EndorsementData(
            Number: position + 1,
            BusinessNumber: record.BusinessNumber!,
            LegalName: record.LegalName,
            DateUtc: approvals[position].DecidedAtUtc,
            Text: EndorsementText(registrationCase, record),
            ProcessNumber: registrationCase.CaseReference);

        return await ArchiveAsync(
            _renderer.RenderEndorsement(data),
            DocumentType.Endorsement,
            $"Averbamento n.º {data.Number} — {record.BusinessNumber}",
            $"Averbamento-{data.Number}-{record.BusinessNumber}.pdf",
            record,
            registrationCase.Id,
            command.ActorUserId,
            "Certificate.EndorsementIssued",
            cancellationToken);
    }

    public async Task<IssuedCertificateResult> HandleAsync(
        IssueActivityAuthorizationCommand command,
        CancellationToken cancellationToken = default)
    {
        var record = await LoadIssuableRecordAsync(command.BusinessRecordId, cancellationToken);
        var activityIds = record.Activities.Where(a => a.IsActive).Select(a => a.EconomicActivityId).ToList();
        if (activityIds.Count == 0)
            throw new InvalidOperationException("The business has no activities to authorise.");

        var catalog = await _db.EconomicActivities.AsNoTracking()
            .Where(a => activityIds.Contains(a.Id))
            .ToListAsync(cancellationToken);
        var unclassified = catalog.Where(a => a.RiskLevel == ActivityRiskLevel.Unclassified).Select(a => a.Code).ToList();
        if (unclassified.Count > 0)
            throw new InvalidOperationException(
                $"Set the risk level of {string.Join(", ", unclassified)} in the activity classification before issuing an authorization.");

        // The authorization covers all the business's activities at the risk of the riskiest one
        var risk = catalog.Max(a => a.RiskLevel);
        var origin = await OriginatingCaseAsync(record.Id, cancellationToken);
        var now = DateTime.UtcNow;
        var data = new ActivityAuthorizationData(
            risk,
            record.BusinessNumber!,
            record.LegalName,
            record.TaxIdentificationNumber,
            FormatAddress(record.RegisteredAddress),
            CurrentActivities(record),
            now);

        return await ArchiveAsync(
            _renderer.RenderActivityAuthorization(data),
            DocumentType.ActivityAuthorization,
            $"Autorização de Atividade Económica ({risk}) — {record.BusinessNumber}",
            $"Autorizacao-{record.BusinessNumber}-{now:yyyyMMdd-HHmmss}.pdf",
            record,
            origin?.Id,
            command.ActorUserId,
            "Certificate.AuthorizationIssued",
            cancellationToken);
    }

    private async Task<BusinessRecord> LoadIssuableRecordAsync(Guid id, CancellationToken cancellationToken)
    {
        var record = await _db.BusinessRecords
            .Include(b => b.Activities)
            .Include(b => b.Representatives)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Business record '{id}' was not found.");

        if (string.IsNullOrWhiteSpace(record.BusinessNumber))
            throw new InvalidOperationException("The business has no registration number yet.");
        // Draft: approved and waiting for the owner to collect the certificate and declare commencement
        if (record.Status is not (BusinessStatus.Draft or BusinessStatus.Active))
            throw new InvalidOperationException($"Certificates cannot be issued while the business is {record.Status}.");
        return record;
    }

    private Task<RegistrationCase?> OriginatingCaseAsync(Guid recordId, CancellationToken cancellationToken) =>
        _db.RegistrationCases.AsNoTracking()
            .Where(c => c.BusinessRecordId == recordId && c.CaseType == CaseType.NewRegistration)
            .OrderBy(c => c.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<IssuedCertificateResult> ArchiveAsync(
        byte[] pdf,
        DocumentType type,
        string title,
        string fileName,
        BusinessRecord record,
        Guid? caseId,
        Guid actorUserId,
        string auditAction,
        CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream(pdf);
        var stored = await _storage.SaveAsync(stream, fileName, cancellationToken);

        var document = Document.Create(
            title,
            type,
            actorUserId,
            caseId: caseId,
            businessRecordId: record.Id,
            description: "Issued by SERVE, I.P. through SERVE Digital.");
        document.AddVersion(fileName, "application/pdf", stored.FileSizeBytes, stored.StoragePath, stored.Sha256Checksum, actorUserId);
        await _db.Documents.AddAsync(document, cancellationToken);

        await _audit.RecordAsync(
            actionType: auditAction,
            targetEntityType: "BusinessRecord",
            targetEntityId: record.Id.ToString(),
            actorUserId: actorUserId,
            detail: $"{title} issued.",
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        return new IssuedCertificateResult(document.Id, fileName);
    }

    private static List<CertificateActivity> CurrentActivities(BusinessRecord record) =>
        record.Activities
            .Where(a => a.IsActive)
            .OrderByDescending(a => a.IsPrimary)
            .ThenBy(a => a.ActivityCode, StringComparer.Ordinal)
            .Select(a => new CertificateActivity(a.ActivityCode, a.Description))
            .ToList();

    private static string? FormatAddress(BusinessAddress? address)
    {
        if (address is null)
            return null;
        var parts = new[]
        {
            address.StreetAddress,
            address.Suco is null ? null : $"Suco {address.Suco}",
            address.AdministrativePost is null ? null : $"Posto Administrativo {address.AdministrativePost}",
            $"Município {address.Municipality}",
        };
        return string.Join(", ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
    }

    /// <summary>The averbamento wording, in Portuguese like the rest of the register.</summary>
    private static string EndorsementText(RegistrationCase registrationCase, BusinessRecord record) =>
        registrationCase.CaseType switch
        {
            CaseType.ActivityAddition =>
                "Inscrição das atividades económicas, nos termos do Decreto-Lei n.º 83/2022: " +
                string.Join("; ", registrationCase.ProposedActivities
                    .OrderBy(a => a.ActivityCode, StringComparer.Ordinal)
                    .Select(a => $"{a.ActivityCode} — {a.Description}")) + ".",
            CaseType.RegisterChange => RegisterChangeText(registrationCase),
            CaseType.Renewal =>
                record.ExpirationDateUtc is { } until
                    ? $"Renovação do registo, válido até {until.ToString("d 'de' MMMM 'de' yyyy", Pt)}."
                    : "Renovação do registo.",
            _ =>
                $"Alteração do registo: firma «{registrationCase.LegalName}», " +
                $"{CertificateText.LegalForm(registrationCase.BusinessType)}." +
                (registrationCase.Address is { } address ? $" Nova sede: {address}." : "") +
                (registrationCase.ShareCapital is { } capital
                    ? $" Capital social: USD {capital.ToString("N2", Pt)}, distribuído por " +
                      string.Join("; ", registrationCase.ProposedContributions
                          .OrderByDescending(c => c.Amount)
                          .Select(c => $"{c.FullName} ({c.Amount.ToString("N2", Pt)})")) + "."
                    : "") +
                (string.IsNullOrWhiteSpace(registrationCase.ChangeReason) ? "" : $" Motivo: {registrationCase.ChangeReason.Trim()}"),
        };

    private static string RegisterChangeText(RegistrationCase c)
    {
        string Removed(RemovalKind kind) => string.Join("; ", c.ProposedRemovals.Where(r => r.Kind == kind).Select(r => r.Description));
        var parts = new[]
        {
            ("Cessação das atividades económicas", Removed(RemovalKind.Activity)),
            ("Inscrição das atividades económicas", string.Join("; ", c.ProposedActivities.Select(a => $"{a.ActivityCode} — {a.Description}"))),
            ("Cessação de funções", Removed(RemovalKind.Representative)),
            ("Inscrição de titulares e representantes", string.Join("; ", c.ProposedPeople.Select(p => p.FullName))),
        };
        return string.Join(" ", parts.Where(p => p.Item2.Length > 0).Select(p => $"{p.Item1}: {p.Item2}."));
    }
}

public static class CertificateText
{
    /// <summary>The legal form as the Company Law names it.</summary>
    public static string LegalForm(BusinessType type) => type switch
    {
        BusinessType.SoleTrader => "Empresário em Nome Individual",
        BusinessType.SingleShareholderCompany => "Sociedade Unipessoal por Quotas",
        BusinessType.LimitedLiabilityCompany => "Sociedade por Quotas",
        BusinessType.JointStockCompany => "Sociedade Anónima",
        BusinessType.ForeignBranch => "Sucursal de Sociedade Estrangeira",
        BusinessType.StateOwnedEnterprise => "Empresa Pública",
        _ => type.ToString(),
    };

    /// <summary>Portuguese name of an identity document type captured on SERVE_F_1-3.</summary>
    public static string? IdDocument(string? type) => type switch
    {
        null => null,
        "NationalId" => "Bilhete de Identidade",
        "ElectoralCard" => "Cartão Eleitoral",
        "Passport" => "Passaporte",
        "ResidencePermit" => "Autorização de Residência",
        _ => type,
    };
}

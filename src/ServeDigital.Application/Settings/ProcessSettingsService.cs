using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Governance;

namespace ServeDigital.Application.Settings;

/// <summary>Process rules that administrators switch on or off.</summary>
public sealed record ProcessSettingsDto(bool RequireNameCertificateForNameChange, bool RequireCertificateBeforeActivation);

/// <summary>Reads and changes the process rules. Always reads the database, so a change applies at once everywhere.</summary>
public sealed class ProcessSettingsService
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public ProcessSettingsService(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<ProcessSettingsDto> GetAsync(CancellationToken cancellationToken = default) =>
        ToDto(await _db.ProcessSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken) ?? new ProcessSettings());

    public async Task<ProcessSettingsDto> UpdateAsync(
        ProcessSettingsDto rules, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var settings = await _db.ProcessSettings.FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
            _db.ProcessSettings.Add(settings = new ProcessSettings());

        var before = ToDto(settings);
        if (before == rules) return before;

        settings.Update(rules.RequireNameCertificateForNameChange, rules.RequireCertificateBeforeActivation, actorUserId);
        await _audit.RecordAsync(
            actionType: "Settings.ProcessRulesChanged",
            targetEntityType: "ProcessSettings",
            targetEntityId: settings.Id.ToString(),
            actorUserId: actorUserId,
            detail: $"Before: {before}; after: {rules}",
            cancellationToken: cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return rules;
    }

    private static ProcessSettingsDto ToDto(ProcessSettings s) =>
        new(s.RequireNameCertificateForNameChange, s.RequireCertificateBeforeActivation);
}

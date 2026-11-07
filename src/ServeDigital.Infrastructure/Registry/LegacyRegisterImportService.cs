using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;
using ServeDigital.Infrastructure.Persistence;

namespace ServeDigital.Infrastructure.Registry;

/// <summary>One list of businesses that can be loaded, with how many of its rows are already in the register.</summary>
public sealed record LegacyListInfo(string Key, string Label, string BusinessType, int Rows, int Loaded);

/// <summary>Outcome of loading one list.</summary>
public sealed record LegacyLoadResult(string Key, int Total, int Inserted, int Skipped, long ElapsedMs);

/// <summary>
/// Loads the businesses SERVE, I.P. already registered (its published lists) into the register.
///
/// <para>
/// The lists are idempotent SQL files, one per business type, produced by <c>scripts/legacy-import</c> and placed in
/// the folder named by <c>LegacyImport:DataPath</c> (never inside the Docker image: they hold personal data).
/// A file is named <c>legacy-&lt;key&gt;.sql</c> and starts with a header line
/// <c>-- serve-legacy-import key=… type=… rows=… label=…</c>. Only files of that exact shape in that folder are run,
/// and the caller names a list by key, never a path.
/// </para>
/// </summary>
public sealed class LegacyRegisterImportService
{
    private static readonly Regex FileName = new(@"^legacy-[a-z0-9-]+\.sql$", RegexOptions.Compiled);
    private static readonly Regex Header = new(
        @"^--\s*serve-legacy-import\s+key=(?<key>[a-z0-9-]+)\s+type=(?<type>\w+)\s+rows=(?<rows>\d+)\s+label=(?<label>.+?)\s*$",
        RegexOptions.Compiled);

    // One load at a time: they all write to the same tables and a second run would only wait on the first's locks.
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private readonly ApplicationDbContext _db;
    private readonly string? _dataPath;
    private readonly ILogger<LegacyRegisterImportService> _logger;

    public LegacyRegisterImportService(
        ApplicationDbContext db, IConfiguration configuration, ILogger<LegacyRegisterImportService> logger)
    {
        _db = db;
        _logger = logger;
        var path = configuration["LegacyImport:DataPath"];
        _dataPath = string.IsNullOrWhiteSpace(path) ? null : Path.GetFullPath(path);
    }

    public async Task<IReadOnlyList<LegacyListInfo>> ListAsync(CancellationToken cancellationToken)
    {
        var lists = new List<LegacyListInfo>();
        foreach (var (key, label, type, rows) in Discover())
            lists.Add(new LegacyListInfo(key, label, type, rows, await CountLoadedAsync(key, cancellationToken)));
        return lists.OrderBy(l => l.Label).ToList();
    }

    /// <summary>The configured folder, or null when the feature is not set up on this server.</summary>
    public string? DataPath => _dataPath;

    public async Task<LegacyLoadResult?> LoadAsync(string key, CancellationToken cancellationToken)
    {
        var file = Files().FirstOrDefault(f => ReadHeader(f)?.Key == key);
        if (file is null) return null;
        var header = ReadHeader(file)!;

        await Gate.WaitAsync(cancellationToken);
        try
        {
            var watch = Stopwatch.StartNew();
            var before = await CountLoadedAsync(key, cancellationToken);
            var script = await File.ReadAllTextAsync(file, cancellationToken);

            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
            var connection = (NpgsqlConnection)_db.Database.GetDbConnection();
            // The script holds braces and quotes of its own, so it goes straight to Npgsql, never through string formatting.
            await using (var command = new NpgsqlCommand(script, connection, (NpgsqlTransaction)transaction.GetDbTransaction()))
            {
                command.CommandTimeout = 1800;
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);

            var after = await CountLoadedAsync(key, cancellationToken);
            var inserted = after - before;
            _logger.LogWarning("Legacy register list {Key} loaded: {Inserted} inserted, {Skipped} already present",
                key, inserted, header.Rows - inserted);
            return new LegacyLoadResult(key, header.Rows, inserted, header.Rows - inserted, watch.ElapsedMilliseconds);
        }
        finally
        {
            Gate.Release();
        }
    }

    private Task<int> CountLoadedAsync(string key, CancellationToken cancellationToken) =>
        _db.Database
            .SqlQuery<int>($"""SELECT count(*)::int AS "Value" FROM registry."BusinessRecordHistories" WHERE "FieldName" = 'LegacyImport' AND "NewValue" LIKE {key + ":%"}""")
            .SingleAsync(cancellationToken);

    private IEnumerable<string> Files() =>
        _dataPath is not null && Directory.Exists(_dataPath)
            ? Directory.EnumerateFiles(_dataPath, "legacy-*.sql").Where(f => FileName.IsMatch(Path.GetFileName(f)))
            : [];

    private IEnumerable<(string Key, string Label, string Type, int Rows)> Discover() =>
        Files().Select(ReadHeader).Where(h => h is not null).Select(h => (h!.Key, h.Label, h.Type, h.Rows));

    private sealed record FileHeader(string Key, string Label, string Type, int Rows);

    private static FileHeader? ReadHeader(string file)
    {
        using var reader = new StreamReader(file);
        var match = Header.Match(reader.ReadLine() ?? string.Empty);
        return match.Success
            ? new FileHeader(match.Groups["key"].Value, match.Groups["label"].Value, match.Groups["type"].Value, int.Parse(match.Groups["rows"].Value))
            : null;
    }
}

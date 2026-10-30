using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Infrastructure.Persistence;

namespace ServeDigital.Infrastructure.Services;

/// <summary>
/// Issues registry numbers from PostgreSQL sequences, so they are unique under concurrency.
/// The TL-######## (NUE), CAF-YYYY-###### and REC-YYYY-###### formats are provisional until SERVE, I.P. confirms them.
/// </summary>
public sealed class BusinessNumberGenerator : IBusinessNumberGenerator
{
    public const string SequenceName = "NueSequence";
    public const string CafSequenceName = "CafSequence";
    public const string ReceiptSequenceName = "ReceiptSequence";
    public const string SequenceSchema = "registry";

    private readonly ApplicationDbContext _db;

    public BusinessNumberGenerator(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<string> NextAsync(CancellationToken cancellationToken = default) =>
        $"TL-{await NextValueAsync(SequenceName, cancellationToken):D8}";

    public async Task<string> NextNameCertificateAsync(CancellationToken cancellationToken = default) =>
        $"CAF-{DateTime.UtcNow:yyyy}-{await NextValueAsync(CafSequenceName, cancellationToken):D6}";

    public async Task<string> NextReceiptAsync(CancellationToken cancellationToken = default) =>
        $"REC-{DateTime.UtcNow:yyyy}-{await NextValueAsync(ReceiptSequenceName, cancellationToken):D6}";

    private Task<long> NextValueAsync(string sequence, CancellationToken cancellationToken) =>
        _db.Database
            .SqlQueryRaw<long>($"SELECT nextval('{SequenceSchema}.\"{sequence}\"') AS \"Value\"")
            .SingleAsync(cancellationToken);
}

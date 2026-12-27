using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Abstractions;

namespace SlackWater.Infrastructure;

internal sealed class HarbourTransaction : IHarbourTransaction
{
    private const long HarbourLock = 5_140_001;

    private readonly HarbourDbContext _db;
    private readonly IDbContextTransaction _transaction;

    private HarbourTransaction(HarbourDbContext db, IDbContextTransaction transaction)
    {
        _db = db;
        _transaction = transaction;
    }

    /// <summary>Waits for the lock that every change of the harbour takes. PostgreSQL releases it when the transaction ends.</summary>
    public static async Task<HarbourTransaction> BeginAsync(HarbourDbContext db, CancellationToken cancellationToken)
    {
        var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({HarbourLock})", cancellationToken);
        return new HarbourTransaction(db, transaction);
    }

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        await _db.SaveChangesAsync(cancellationToken);
        await _transaction.CommitAsync(cancellationToken);
    }

    public ValueTask DisposeAsync() => _transaction.DisposeAsync();
}

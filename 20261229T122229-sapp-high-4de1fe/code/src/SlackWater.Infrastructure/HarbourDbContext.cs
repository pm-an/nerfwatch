using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Data;

namespace SlackWater.Infrastructure;

public sealed class HarbourDbContext(DbContextOptions<HarbourDbContext> options) : DbContext(options), IHarbourStore
{
    private const long HarbourLockKey = 0x5_1AC_0A7E2;

    public DbSet<BerthEntity> Berths => Set<BerthEntity>();

    public DbSet<CallEntity> Calls => Set<CallEntity>();

    public DbSet<TidePointEntity> Tides => Set<TidePointEntity>();

    public DbSet<ClosureEntity> Closures => Set<ClosureEntity>();

    public DbSet<RulesEntity> Rules => Set<RulesEntity>();

    public DbSet<CallEventEntity> Events => Set<CallEventEntity>();

    public DbSet<OutboxMessageEntity> Outbox => Set<OutboxMessageEntity>();

    public async Task<IHarbourTransaction> BeginExclusiveAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({HarbourLockKey})", cancellationToken);
        return new HarbourTransaction(transaction);
    }

    public Task<bool> IsReachableAsync(CancellationToken cancellationToken) => Database.CanConnectAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HarbourDbContext).Assembly);

        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties()))
        {
            property.SetColumnName(SnakeCase(property.Name));
        }
    }

    private static string SnakeCase(string name)
    {
        var column = new StringBuilder();
        foreach (var letter in name)
        {
            if (char.IsUpper(letter) && column.Length > 0)
            {
                column.Append('_');
            }

            column.Append(char.ToLowerInvariant(letter));
        }

        return column.ToString();
    }

    private sealed class HarbourTransaction(IDbContextTransaction transaction) : IHarbourTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken) => transaction.CommitAsync(cancellationToken);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}

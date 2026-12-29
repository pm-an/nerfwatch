using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Common;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Infrastructure.Persistence;

public sealed class SlackWaterDbContext(DbContextOptions<SlackWaterDbContext> options) : DbContext(options), ISlackWaterDb
{
    private const long HarbourChangeLock = 5_150_001;

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> TidePoints => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public DbSet<HarbourClosure> Closures => Set<HarbourClosure>();

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public async Task<IDbContextTransaction> BeginHarbourChangeAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({HarbourChangeLock})", cancellationToken);
        return transaction;
    }

    public Task<bool> AnswersAsync(CancellationToken cancellationToken) => Database.CanConnectAsync(cancellationToken);

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ChangeTracker.DetectChanges();
        var events = ChangeTracker.Entries<CallEvent>().Where(entry => entry.State == EntityState.Added);
        await AddRangeAsync(events.Select(entry => OutboxMessage.For(entry.Entity)).ToList(), cancellationToken);
        return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SlackWaterDbContext).Assembly);
        SnakeCaseNames.Apply(modelBuilder);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<CallStatus>().HaveConversion<string>();
        configurationBuilder.Properties<CallEventKind>().HaveConversion<string>();
    }
}

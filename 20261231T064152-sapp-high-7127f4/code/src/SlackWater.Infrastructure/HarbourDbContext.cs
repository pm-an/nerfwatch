using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

internal sealed class HarbourDbContext(DbContextOptions<HarbourDbContext> options) : DbContext(options), IHarbourDb
{
    private const long HarbourLock = 5_140_001;

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> TidePoints => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public DbSet<AnnouncedClosure> Closures => Set<AnnouncedClosure>();

    public async Task<IDbContextTransaction> BeginHarbourChangeAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({HarbourLock})", cancellationToken);
        return transaction;
    }

    public Task<bool> AnswersAsync(CancellationToken cancellationToken) => Database.CanConnectAsync(cancellationToken);

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        AddOutboxMessages();
        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Conventions.Add(_ => new SnakeCaseNames());

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HarbourDbContext).Assembly);

    private void AddOutboxMessages()
    {
        var messages =
            from call in ChangeTracker.Entries<ShipCall>().Select(entry => entry.Entity)
            from change in call.Events
            where Entry(change).State == EntityState.Added
            select new OutboxMessage
            {
                CallId = call.PublicId,
                OccurredAt = change.At,
                Kind = change.Kind.ToString(),
                Payload = JsonSerializer.Serialize(new { call.VesselName, call.Revision, change.Details }, JsonSerializerOptions.Web),
            };
        AddRange(messages.ToList());
    }
}

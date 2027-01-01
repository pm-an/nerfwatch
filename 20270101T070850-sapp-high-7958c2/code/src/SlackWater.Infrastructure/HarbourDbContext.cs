using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Data;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Infrastructure;

public sealed partial class HarbourDbContext(DbContextOptions<HarbourDbContext> options) : DbContext(options), IHarbourDb
{
    private const long HarbourLock = 0x536C61636B;

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> TidePoints => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public DbSet<AnnouncedClosure> Closures => Set<AnnouncedClosure>();

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public async Task<IDbContextTransaction> BeginExclusiveAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({HarbourLock})", cancellationToken);
        return transaction;
    }

    public Task<bool> AnswersAsync(CancellationToken cancellationToken) => Database.CanConnectAsync(cancellationToken);

    /// <summary>Adds the outbox message of every new call event, so that one is never saved without the other.</summary>
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ChangeTracker.DetectChanges();
        foreach (var change in ChangeTracker.Entries<CallEvent>().Where(entry => entry.State == EntityState.Added).ToList())
        {
            var call = ChangeTracker.Entries<ShipCall>().Single(entry => entry.Entity.Events.Contains(change.Entity)).Entity;
            Set<OutboxMessage>().Add(OutboxMessage.For(call, change.Entity));
        }

        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HarbourDbContext).Assembly);
        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(type => type.GetProperties()))
        {
            property.SetColumnName(WordStart().Replace(property.Name, "_$0").ToLowerInvariant());
        }
    }

    [GeneratedRegex("(?<!^)[A-Z]")]
    private static partial Regex WordStart();
}

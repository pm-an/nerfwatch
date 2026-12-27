using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

public sealed class HarbourDbContext(DbContextOptions<HarbourDbContext> options) : DbContext(options), IHarbourDb
{
    private const long HarbourLockKey = 0x534C41434B;

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> Tides => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public DbSet<ClosureEntry> Closures => Set<ClosureEntry>();

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<CallEvent> Events => Set<CallEvent>();

    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    public async Task<IDbContextTransaction> BeginExclusiveAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({HarbourLockKey})", cancellationToken);
        return transaction;
    }

    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) => Database.CanConnectAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.Entity<Berth>(berth =>
        {
            berth.ToTable("berths");
            berth.HasKey(b => b.Code);
            berth.Property(b => b.Length);
            berth.Property(b => b.Depth);
            berth.Property(b => b.HasShorePower);
        });
        modelBuilder.Entity<TidePoint>(tide =>
        {
            tide.ToTable("tide_points");
            tide.HasKey(t => t.At);
            tide.Property(t => t.Height);
        });
        modelBuilder.Entity<HarbourRules>(rules =>
        {
            rules.ToTable("harbour_rules");
            rules.HasKey(r => r.ValidFrom);
            rules.Property(r => r.ChannelDepth);
            rules.Property(r => r.UnderKeelClearance);
            rules.Property(r => r.BerthClearance);
            rules.Property(r => r.Turnaround);
            rules.Property(r => r.Transit);
        });
        ModelCalls(modelBuilder);
    }

    private static void ModelCalls(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ClosureEntry>(closure =>
        {
            closure.ToTable("closures");
            closure.HasIndex(c => c.PublicId).IsUnique();
            closure.HasIndex(c => c.To);
        });
        modelBuilder.Entity<ShipCall>(call =>
        {
            call.ToTable("calls");
            call.HasIndex(c => c.PublicId).IsUnique();
            call.HasIndex(c => new { c.Status, c.PlannedArrival });
            call.Property(c => c.Status).HasConversion<string>();
            call.HasOne<Berth>().WithMany().HasForeignKey(c => c.PlannedBerth);
        });
        modelBuilder.Entity<CallEvent>(entry =>
        {
            entry.ToTable("call_events");
            entry.Property(e => e.Kind).HasConversion<string>();
            entry.HasOne(e => e.Call).WithMany().HasForeignKey(e => e.CallId);
        });
        modelBuilder.Entity<OutboxMessage>(message =>
        {
            message.ToTable("outbox_messages");
            message.Property(m => m.Kind).HasConversion<string>();
            message.Property(m => m.Payload).HasColumnType("jsonb");
        });
    }
}

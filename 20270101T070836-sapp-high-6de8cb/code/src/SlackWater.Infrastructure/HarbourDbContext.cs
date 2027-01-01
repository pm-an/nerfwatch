using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SlackWater.Application.Data;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Infrastructure;

public sealed class HarbourDbContext(DbContextOptions<HarbourDbContext> options) : DbContext(options), IHarbourDb
{
    // Any fixed number does; it names the one lock that all changes to the plan queue on.
    private const long PlanningLock = 0x534C41434B;

    private const string Id = "Id";

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> Tides => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public DbSet<ClosureEntry> Closures => Set<ClosureEntry>();

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<CallEvent> Events => Set<CallEvent>();

    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    public async Task<IDbContextTransaction> BeginPlanningAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({PlanningLock})", cancellationToken);
        return transaction;
    }

    public Task<bool> IsAvailableAsync(CancellationToken cancellationToken) =>
        Database.CanConnectAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.Entity<Berth>(berth =>
        {
            berth.ToTable("berths");
            berth.HasKey(entity => entity.Code);
        });
        modelBuilder.Entity<TidePoint>(tide =>
        {
            tide.ToTable("tide_points");
            tide.HasKey(entity => entity.At);
        });
        modelBuilder.Entity<HarbourRules>(rules =>
        {
            rules.ToTable("rule_versions");
            rules.HasKey(entity => entity.ValidFrom);
        });
        modelBuilder.Entity<ClosureEntry>(closure =>
        {
            closure.ToTable("closures");
            closure.HasKey(entity => entity.PublicId);
        });
        ConfigureCalls(modelBuilder);
    }

    private static void ConfigureCalls(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ShipCall>(call =>
        {
            call.ToTable("ship_calls");
            call.Property<long>(Id);
            call.HasKey(Id);
            call.HasIndex(entity => entity.PublicId).IsUnique();
            call.HasIndex(entity => new { entity.Status, entity.PlannedArrival });
            call.Property(entity => entity.PublicId);
            call.Property(entity => entity.VesselName);
            call.Property(entity => entity.Length);
            call.Property(entity => entity.Draught);
            call.Property(entity => entity.NeedsShorePower);
            call.Property(entity => entity.RequestedArrival);
            call.Property(entity => entity.StayMinutes);
            call.Property(entity => entity.Priority);
            call.Property(entity => entity.Status).HasConversion<string>();
            call.Ignore(entity => entity.Stay);
            call.HasOne<Berth>().WithMany().HasForeignKey(entity => entity.PlannedBerth);
        });
        modelBuilder.Entity<CallEvent>(entry =>
        {
            entry.ToTable("call_events");
            entry.Property(entity => entity.Kind).HasConversion<string>();
            entry.HasOne(entity => entity.Call).WithMany().HasForeignKey("ShipCallId").IsRequired();
        });
        modelBuilder.Entity<OutboxMessage>(message =>
        {
            message.ToTable("outbox_messages");
            message.Property(entity => entity.Payload).HasColumnType("jsonb");
        });
    }
}

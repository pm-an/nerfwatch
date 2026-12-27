using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Data;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Infrastructure;

public sealed class SlackWaterDbContext(DbContextOptions<SlackWaterDbContext> options)
    : DbContext(options), ISlackWaterDb
{
    private const long HarbourLockKey = 0x51AC_14A7E5;
    private const string Key = "Id";

    public DbSet<ShipCall> Calls => Set<ShipCall>();

    public DbSet<Berth> Berths => Set<Berth>();

    public DbSet<TidePoint> Tides => Set<TidePoint>();

    public DbSet<HarbourRules> Rules => Set<HarbourRules>();

    public DbSet<HarbourClosure> Closures => Set<HarbourClosure>();

    public DbSet<CallEvent> Events => Set<CallEvent>();

    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) =>
        Database.CanConnectAsync(cancellationToken);

    public async Task<T> RunExclusivelyAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken)
    {
        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({HarbourLockKey})", cancellationToken);
        var result = await work();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.Entity<ShipCall>(ConfigureCall);
        modelBuilder.Entity<CallEvent>(ConfigureEvent);
        modelBuilder.Entity<OutboxMessage>(message =>
        {
            message.ToTable("outbox_messages");
            message.Property(entry => entry.Payload).HasColumnType("jsonb");
        });
        modelBuilder.Entity<HarbourClosure>(closure =>
        {
            closure.ToTable("closures");
            closure.HasIndex(entry => entry.PublicId).IsUnique();
        });
        ConfigureHarbourData(modelBuilder);
    }

    private static void ConfigureCall(EntityTypeBuilder<ShipCall> call)
    {
        call.ToTable("ship_calls");
        call.HasIndex(entry => entry.PublicId).IsUnique();
        call.HasIndex(entry => new { entry.Status, entry.PlannedArrival });
        call.Property(entry => entry.Status).HasConversion<string>();
    }

    private static void ConfigureEvent(EntityTypeBuilder<CallEvent> entry)
    {
        entry.ToTable("call_events");
        entry.Property(item => item.Kind).HasConversion<string>();
        entry.HasOne(item => item.Call).WithMany().IsRequired();
    }

    /// <summary>The domain records carry no database id, so their keys exist only here.</summary>
    private static void ConfigureHarbourData(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Berth>(berth =>
        {
            berth.ToTable("berths");
            berth.Property<long>(Key);
            berth.HasKey(Key);
            berth.HasIndex(entry => entry.Code).IsUnique();
        });
        modelBuilder.Entity<TidePoint>(point =>
        {
            point.ToTable("tide_points");
            point.Property<long>(Key);
            point.HasKey(Key);
            point.HasIndex(entry => entry.At).IsUnique();
        });
        modelBuilder.Entity<HarbourRules>(rules =>
        {
            rules.ToTable("harbour_rules");
            rules.Property<long>(Key);
            rules.HasKey(Key);
            rules.HasIndex(entry => entry.ValidFrom).IsUnique();
        });
    }
}

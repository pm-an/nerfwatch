namespace SlackWater.Application.Data;

public sealed class BerthEntity
{
    public int Id { get; set; }

    public required string Code { get; set; }

    public decimal Length { get; set; }

    public decimal Depth { get; set; }

    public bool HasShorePower { get; set; }
}

public sealed class TidePointEntity
{
    public int Id { get; set; }

    public DateTimeOffset At { get; set; }

    public decimal Height { get; set; }
}

public sealed class ClosureEntity
{
    public long Id { get; set; }

    public Guid PublicId { get; set; }

    public DateTimeOffset From { get; set; }

    public DateTimeOffset To { get; set; }

    public required string Reason { get; set; }
}

public sealed class RulesEntity
{
    public int Id { get; set; }

    public DateTimeOffset ValidFrom { get; set; }

    public decimal ChannelDepth { get; set; }

    public decimal UnderKeelClearance { get; set; }

    public decimal BerthClearance { get; set; }

    public int TurnaroundMinutes { get; set; }

    public int TransitMinutes { get; set; }
}

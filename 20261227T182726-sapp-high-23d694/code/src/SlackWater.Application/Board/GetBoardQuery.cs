using SlackWater.Application.Harbours;

namespace SlackWater.Application.Board;

public sealed record GetBoardQuery(DateTimeOffset From, DateTimeOffset To)
{
    private static readonly TimeSpan UsualPeriod = TimeSpan.FromHours(48);

    /// <summary>Fills in a missing start or end so that the period has its usual length. Without both it starts today.</summary>
    public static GetBoardQuery For(DateTimeOffset? from, DateTimeOffset? to, DateTimeOffset now)
    {
        var start = from ?? to?.AddUpToLimit(-UsualPeriod) ?? new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        return new GetBoardQuery(start, to ?? start.AddUpToLimit(UsualPeriod));
    }
}

using SlackWater.Domain;

namespace SlackWater.Application.Common;

/// <summary>A period of calendar time. It is cut off at the ends of the calendar instead of running over them.</summary>
public readonly record struct Period(DateTimeOffset From, DateTimeOffset To)
{
    public static Period Of(DateTimeOffset arrival, TimeSpan duration) => new(arrival, Later(arrival, duration));

    public static Period Covering(IEnumerable<Period> periods) => periods.Aggregate((all, next) => new Period(
        all.From < next.From ? all.From : next.From,
        all.To > next.To ? all.To : next.To));

    public Interval Interval => Interval.Between(From, To);

    public Period WidenedBy(TimeSpan margin) => new(
        From - DateTimeOffset.MinValue > margin ? From - margin : DateTimeOffset.MinValue,
        Later(To, margin));

    private static DateTimeOffset Later(DateTimeOffset time, TimeSpan duration) =>
        DateTimeOffset.MaxValue - time > duration ? time + duration : DateTimeOffset.MaxValue;
}

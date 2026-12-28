using SlackWater.Domain;

namespace SlackWater.Application.Harbour;

/// <summary>The time in which a search for a place can put a visit.</summary>
internal static class SearchPeriod
{
    public static Period Of(Visit visit) =>
        new(visit.RequestedArrival, visit.RequestedArrival + ArrivalGrid.LongestDelay + visit.Stay);
}

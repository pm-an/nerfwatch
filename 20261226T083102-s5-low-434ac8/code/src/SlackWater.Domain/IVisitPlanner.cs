namespace SlackWater.Domain;

public interface IVisitPlanner
{
    /// <summary>Tide height rounded to millimetres, or null when the points do not cover the moment.</summary>
    decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at);

    /// <summary>Codes of every broken rule, each at most once. Empty when the plan is valid.</summary>
    IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival);

    /// <summary>The suggested slot, or null when none fits.</summary>
    Slot? Suggest(HarbourState state, Visit visit);
}

namespace SlackWater.Domain;

/// <summary>The steps of one call that fall under the same version of the rules.</summary>
internal sealed record Phase(int Id, Visit Visit, HarbourRules Rules, int FirstStep, int LastStep)
{
    /// <summary>The times of the visit relative to its own arrival.</summary>
    public VisitTimes Times => new(Rules, new Period(0, Visit.Stay.Ticks));
}

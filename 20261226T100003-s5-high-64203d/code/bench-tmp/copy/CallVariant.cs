namespace SlackWater.Domain;

/// <summary>One call under one version of the harbour rules, with the arrival steps at which that version is in force.</summary>
internal sealed record CallVariant(int Call, Visit Visit, HarbourRules Rules, StepRange Steps)
{
    /// <summary>The end of the inbound transit at step 0.</summary>
    public DateTimeOffset InboundEnd => Visit.RequestedArrival;

    /// <summary>The end of the outbound transit at step 0.</summary>
    public DateTimeOffset OutboundEnd => Visit.RequestedArrival + Visit.Stay + Rules.Transit;

    public static IEnumerable<CallVariant> For(int call, Visit visit, IReadOnlyList<HarbourRules> rules, int stepCount, TimeSpan step)
    {
        var versions = rules.OrderBy(version => version.ValidFrom).ToList();
        for (var index = 0; index < versions.Count; index++)
        {
            var first = index == 0 ? 0 : FirstStepOf(versions[index]);
            var next = index == versions.Count - 1 ? stepCount : FirstStepOf(versions[index + 1]);
            if (first < next)
            {
                yield return new CallVariant(call, visit, versions[index], new StepRange(first, next - 1));
            }
        }

        int FirstStepOf(HarbourRules version) =>
            (int)Math.Clamp(Math.Ceiling((version.ValidFrom - visit.RequestedArrival) / step), 0, stepCount);
    }

    /// <summary>The differences "own step minus other step" at which the two ships cannot share a berth.</summary>
    public StepRange BerthConflict(CallVariant other, TimeSpan step)
    {
        var turnaround = Rules.Turnaround > other.Rules.Turnaround ? Rules.Turnaround : other.Rules.Turnaround;
        return StepRange.Between(
            other.Visit.RequestedArrival - Visit.Stay - turnaround,
            other.Visit.RequestedArrival + other.Visit.Stay + turnaround,
            Visit.RequestedArrival,
            step);
    }
}

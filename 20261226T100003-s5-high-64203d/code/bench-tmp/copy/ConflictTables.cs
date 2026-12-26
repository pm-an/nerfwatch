namespace SlackWater.Domain;

/// <summary>
/// When two added ships are in each other's way, worked out once for every pair.
/// The search reads the tables millions of times, so they are flat arrays in fields: a Debug build does not inline properties.
/// </summary>
internal sealed class ConflictTables
{
    /// <summary>First and last tick taken by the inbound transit, then by the outbound transit.</summary>
    public const int TakenPerClock = 4;

    public ConflictTables(IReadOnlyList<CallVariant> variants, DateTimeOffset origin, int stepCount, TimeSpan step)
    {
        VariantCount = variants.Count;
        FirstStep = [.. variants.Select(variant => variant.Steps.First)];
        LastStep = [.. variants.Select(variant => variant.Steps.Last)];

        var berths = variants.SelectMany(own => variants.Select(other => own.BerthConflict(other, step))).ToList();
        BerthFirst = [.. berths.Select(range => range.First)];
        BerthLast = [.. berths.Select(range => range.Last)];

        var inbound = variants.Select(variant => TransitClock.For(variant.InboundEnd, variant.Rules.Transit, origin, step)).ToList();
        var outbound = variants.Select(variant => TransitClock.For(variant.OutboundEnd, variant.Rules.Transit, origin, step)).ToList();
        var clocks = inbound.Concat(outbound).Distinct().ToList();
        ClockCount = clocks.Count;
        InboundClock = [.. inbound.Select(clock => clocks.IndexOf(clock))];
        OutboundClock = [.. outbound.Select(clock => clocks.IndexOf(clock))];
        InboundTick = [.. variants.Zip(inbound, (variant, clock) => clock.TickAt(variant.InboundEnd, step))];
        OutboundTick = [.. variants.Zip(outbound, (variant, clock) => clock.TickAt(variant.OutboundEnd, step))];
        Taken = [.. from variant in variants
            from clock in clocks
            from end in new[] { variant.InboundEnd, variant.OutboundEnd }
            let range = clock.TakenBy(end, variant.Rules.Transit, step)
            from tick in new[] { range.First, range.Last }
            select tick];

        // A search word that starts inside a clock word also reads the next one.
        ClockWords = ((OutboundTick.Concat(Taken).DefaultIfEmpty().Max() + stepCount) / StepMask.WordBits) + 3;
    }

    public readonly int VariantCount;

    /// <summary>First and last step per variant.</summary>
    public readonly int[] FirstStep;

    public readonly int[] LastStep;

    /// <summary>Per pair of variants, the step differences that rule out a shared berth.</summary>
    public readonly int[] BerthFirst;

    public readonly int[] BerthLast;

    public readonly int ClockCount;

    public readonly int ClockWords;

    public readonly int[] InboundClock;

    public readonly int[] OutboundClock;

    /// <summary>The tick, on its own clock, at which each transit ends at step 0.</summary>
    public readonly int[] InboundTick;

    public readonly int[] OutboundTick;

    /// <summary>Per variant and clock, the ticks taken at step 0.</summary>
    public readonly int[] Taken;
}

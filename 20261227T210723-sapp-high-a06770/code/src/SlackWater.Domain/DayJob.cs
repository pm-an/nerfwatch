using System.Runtime.InteropServices;

namespace SlackWater.Domain;

/// <summary>Steps of one call that share a version of the rules.</summary>
internal struct RuleSegment(int step, long transit, long turnaround)
{
    public readonly int First = step;
    public int Last = step;
    public readonly long Transit = transit;
    public readonly long Turnaround = turnaround;
}

/// <summary>One call of a day plan, with every slot that the fixed state leaves open to it.</summary>
internal sealed class DayJob
{
    public const int Words = 10;

    private DayJob(DayCall call, int berths)
    {
        Call = call;
        Requested = call.Visit.RequestedArrival.UtcTicks;
        Stay = call.Visit.Stay.Ticks;
        Open = new ulong[berths * Words];
    }

    // Fields, not properties: the search reads these far too often for a Debug build to call a getter.
    public readonly DayCall Call;

    public readonly long Requested;

    public readonly long Stay;

    /// <summary>One bit per step, <see cref="Words"/> words per berth.</summary>
    public ulong[] Open { get; }

    public RuleSegment[] Segments = [];

    /// <summary>The earliest tick that any stay of this call can concern.</summary>
    public long ReachStart;

    /// <summary>The latest tick that any stay of this call can concern.</summary>
    public long ReachEnd;

    public bool HasSlot => Array.Exists(Open, word => word != 0);

    public long ArrivalAt(int step) => Requested + (step * SuggestionWindow.StepTicks);

    public static DayJob For(Harbour harbour, DayCall call)
    {
        var job = new DayJob(call, harbour.Berths.Count);
        var segments = new List<RuleSegment>();
        var codes = new List<string>();
        for (var step = 0; step < SuggestionWindow.StepCount(job.Requested); step++)
        {
            var times = harbour.TimesOf(job.ArrivalAt(step), call.Visit.Stay);
            Extend(segments, step, times.Rules);
            job.OpenStep(harbour, times, step, codes);
        }

        job.Segments = [.. segments];
        var margin = segments.Max(segment => segment.Transit + segment.Turnaround);
        job.ReachStart = job.Requested - margin;
        job.ReachEnd = job.ArrivalAt(segments[^1].Last) + job.Stay + margin;
        return job;
    }

    private static void Extend(List<RuleSegment> segments, int step, HarbourRules rules)
    {
        var (transit, turnaround) = (rules.Transit.Ticks, rules.Turnaround.Ticks);
        if (segments.Count > 0 && segments[^1].Transit == transit && segments[^1].Turnaround == turnaround)
        {
            CollectionsMarshal.AsSpan(segments)[^1].Last = step;
        }
        else
        {
            segments.Add(new(step, transit, turnaround));
        }
    }

    private void OpenStep(Harbour harbour, VisitTimes times, int step, List<string> codes)
    {
        codes.Clear();
        harbour.AddChannelViolations(Call.Visit, times, codes);
        if (codes.Count > 0)
        {
            return;
        }

        for (var berth = 0; berth < harbour.Berths.Count; berth++)
        {
            codes.Clear();
            harbour.AddBerthViolations(Call.Visit, times, harbour.Berths[berth], codes);
            if (codes.Count == 0)
            {
                Open[(berth * Words) + (step / 64)] |= 1UL << (step % 64);
            }
        }
    }
}

namespace SlackWater.Domain;

/// <summary>
/// For two waiting calls, every "own step minus other step" that would break a traffic rule, one bit each.
/// They depend only on the two calls and the rules in force at each arrival, so the search never compares times.
/// </summary>
internal sealed class DaySeparations
{
    /// <summary>The bit for a difference of zero; the bits before it are for an own arrival at an earlier step.</summary>
    public const int ZeroBit = DayOpenings.WordCount * DayOpenings.WordBits;

    /// <summary>Words per pair: all differences, and one spare word so that any 64 bits can be read from two words.</summary>
    public const int EntrySize = (DayOpenings.WordCount * 2) + 1;

    private readonly DayOpenings _openings;

    public DaySeparations(DayOpenings openings)
    {
        _openings = openings;
        VersionCount = openings.Rules.Count;
        var visits = openings.Calls.Count * VersionCount;
        Channel = new ulong[visits * visits * EntrySize];
        Berth = new ulong[visits * visits * EntrySize];
        VersionStarts = new int[openings.Calls.Count * (VersionCount + 1)];
        for (var own = 0; own < visits; own++)
        {
            for (var other = 0; other < visits; other++)
            {
                AddPair(own, other, ((own * visits) + other) * EntrySize);
            }
        }

        for (var call = 0; call < openings.Calls.Count; call++)
        {
            AddVersionStarts(call);
        }
    }

    public int VersionCount { get; }

    /// <summary>Differences at which two transits overlap. Indexed by own call and version, then other call and version.</summary>
    public ulong[] Channel { get; }

    /// <summary>Differences at which the stays are too close for one berth. Indexed like <see cref="Channel"/>.</summary>
    public ulong[] Berth { get; }

    /// <summary>For each call the first step of each version, followed by the step count.</summary>
    public int[] VersionStarts { get; }

    private void AddVersionStarts(int call)
    {
        var first = call * (VersionCount + 1);
        for (var version = 1; version < VersionCount; version++)
        {
            var wait = _openings.Rules[version].ValidFrom - _openings.Calls[call].Visit.RequestedArrival;
            VersionStarts[first + version] = (int)Math.Clamp(Math.Ceiling(wait / DayOpenings.Step), 0, DayOpenings.StepCount);
        }

        VersionStarts[first + VersionCount] = DayOpenings.StepCount;
    }

    private void AddPair(int own, int other, int entry)
    {
        var (visit, rules) = (_openings.Calls[own / VersionCount].Visit, _openings.Rules[own % VersionCount]);
        var (otherVisit, otherRules) = (_openings.Calls[other / VersionCount].Visit, _openings.Rules[other % VersionCount]);
        var (stay, transit) = (visit.Stay, rules.Transit);
        var (otherStay, otherTransit) = (otherVisit.Stay, otherRules.Transit);
        var turnaround = rules.Turnaround > otherRules.Turnaround ? rules.Turnaround : otherRules.Turnaround;
        var gap = visit.RequestedArrival - otherVisit.RequestedArrival;

        AddRange(Channel, entry, -otherTransit - gap, transit - gap);
        AddRange(Channel, entry, otherStay - gap, otherStay + otherTransit + transit - gap);
        AddRange(Channel, entry, -stay - transit - otherTransit - gap, -stay - gap);
        AddRange(Channel, entry, otherStay - stay - transit - gap, otherStay - stay + otherTransit - gap);
        AddRange(Berth, entry, -stay - turnaround - gap, otherStay + turnaround - gap);
    }

    private static void AddRange(ulong[] differences, int entry, TimeSpan after, TimeSpan before)
    {
        var first = Math.Max((int)Math.Floor(after / DayOpenings.Step) + 1, -ZeroBit);
        var last = Math.Min((int)Math.Ceiling(before / DayOpenings.Step) - 1, ZeroBit - 1);
        for (var bit = first + ZeroBit; bit <= last + ZeroBit; bit++)
        {
            differences[entry + (bit / DayOpenings.WordBits)] |= 1UL << (bit % DayOpenings.WordBits);
        }
    }
}

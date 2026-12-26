using System.Collections;
using System.Runtime.InteropServices;

namespace SlackWater.Domain;

/// <summary>The slots of every call that a placed call rules out: at any berth, and at its own berth.</summary>
internal sealed record Conflicts(BitArray Channel, BitArray Berth);

/// <summary>
/// Knows which slots of which calls exclude each other. The slots of all calls lie side by side in one bit array,
/// so that a single library call combines the conflicts of a placed call with those of the others.
/// </summary>
internal sealed class ConflictMap
{
    private const int BitsPerWord = 64;
    private readonly CandidateCall[] _calls;
    private readonly Conflicts?[][] _known;

    public ConflictMap(CandidateCall[] calls)
    {
        _calls = calls;
        _known = [.. calls.Select(call => new Conflicts?[call.Steps.Length])];
        FirstWords = new int[calls.Length];
        for (var call = 0; call < calls.Length; call++)
        {
            FirstWords[call] = WordCount;
            WordCount += calls[call].WordCount;
        }
    }

    public int WordCount { get; }

    /// <summary>Where the slots of each call start in the shared bit array.</summary>
    public int[] FirstWords { get; }

    public static Span<ulong> Words(BitArray bits) => MemoryMarshal.Cast<byte, ulong>(CollectionsMarshal.AsBytes(bits));

    public BitArray CreateBits() => new(WordCount * BitsPerWord);

    public Conflicts Of(int call, int slot) => _known[call][slot] ??= Find(call, slot);

    public bool Excludes(Conflicts conflicts, int call, int slot, bool sameBerth)
    {
        var bit = (FirstWords[call] * BitsPerWord) + slot;
        return conflicts.Channel[bit] || (sameBerth && conflicts.Berth[bit]);
    }

    private Conflicts Find(int placedCall, int slot)
    {
        var conflicts = new Conflicts(CreateBits(), CreateBits());
        var placed = _calls[placedCall];
        var step = placed.Steps[slot];
        var rules = placed.RulesPeriods.First(period => step < period.EndStep).Rules;
        var arrival = placed.Arrival(slot);
        for (var call = 0; call < _calls.Length; call++)
        {
            foreach (var period in _calls[call].RulesPeriods)
            {
                var row = new Row(_calls[call], period, FirstWords[call]);
                MarkChannel(Words(conflicts.Channel), row, arrival, placed.Visit.Stay, rules.Transit);
                MarkBerth(Words(conflicts.Berth), row, arrival, placed.Visit.Stay, rules.Turnaround);
            }
        }

        return conflicts;
    }

    private static void MarkChannel(Span<ulong> words, Row row, DateTimeOffset arrival, TimeSpan stay, TimeSpan transit)
    {
        var ownStay = row.Call.Visit.Stay;
        var ownTransit = row.Period.Rules.Transit;
        var departure = arrival + stay;
        row.Mark(words, arrival - transit, arrival + ownTransit);
        row.Mark(words, departure, departure + transit + ownTransit);
        row.Mark(words, arrival - transit - ownStay - ownTransit, arrival - ownStay);
        row.Mark(words, departure - ownStay - ownTransit, departure + transit - ownStay);
    }

    private static void MarkBerth(Span<ulong> words, Row row, DateTimeOffset arrival, TimeSpan stay, TimeSpan turnaround)
    {
        var ownTurnaround = row.Period.Rules.Turnaround;
        var gap = turnaround > ownTurnaround ? turnaround : ownTurnaround;
        row.Mark(words, arrival - row.Call.Visit.Stay - gap, arrival + stay + gap);
    }

    private readonly record struct Row(CandidateCall Call, RulesPeriod Period, int FirstWord)
    {
        /// <summary>Marks the slots that arrive after the first and before the second moment.</summary>
        public void Mark(Span<ulong> words, DateTimeOffset after, DateTimeOffset before)
        {
            var requested = Call.Visit.RequestedArrival;
            var firstStep = Math.Max(Period.FirstStep, CandidateFinder.StepsBefore(after - requested + TimeSpan.FromTicks(1)));
            var endStep = Math.Min(Period.EndStep, CandidateFinder.StepsBefore(before - requested));
            if (firstStep >= endStep)
            {
                return;
            }

            var end = Call.SlotsBefore[endStep];
            for (var slot = Call.SlotsBefore[firstStep]; slot < end; slot++)
            {
                words[FirstWord + (slot / BitsPerWord)] |= 1UL << slot;
            }
        }
    }
}

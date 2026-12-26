namespace SlackWater.Domain;

/// <summary>
/// For each option of each call, the options it takes away from the other calls.
/// A row holds two bit sets per call, starting at its offset: options lost at every berth because the
/// channel is busy, then options lost at the same berth. Rows are built on first use, as most never are.
/// </summary>
internal sealed class ConflictTable
{
    private const int RowEffortPerCall = 60;

    private readonly ArrivalOptions[] _options;
    private readonly Effort _effort;
    private readonly int[] _offsets;
    private readonly int _rowLength;
    private readonly ulong[]?[][] _rows;

    public ConflictTable(ArrivalOptions[] options, Effort effort)
    {
        _options = options;
        _effort = effort;
        _offsets = new int[options.Length];
        for (var call = 0; call < options.Length; call++)
        {
            _offsets[call] = _rowLength;
            _rowLength += 2 * options[call].WordCount;
        }

        _rows = [.. options.Select(call => new ulong[]?[call.Count])];
    }

    public int OffsetOf(int call) => _offsets[call];

    public ulong[] RowOf(int call, int option) => _rows[call][option] ??= BuildRow(call, option);

    private ulong[] BuildRow(int call, int option)
    {
        _effort.Spend(RowEffortPerCall * _options.Length);
        var row = new ulong[_rowLength];
        var arrival = _options[call].ArrivalOf(option);
        var placed = new PlacedStay(arrival, arrival + _options[call].Visit.Stay.Ticks, _options[call].RulesOf(option));
        for (var other = 0; other < _options.Length; other++)
        {
            if (other == call)
            {
                continue;
            }

            foreach (var run in _options[other].RuleRuns)
            {
                BlockChannel(row, other, run, placed);
                BlockBerth(row, other, run, placed);
            }
        }

        return row;
    }

    private void BlockChannel(ulong[] row, int other, RuleRun run, PlacedStay placed)
    {
        var stay = _options[other].Visit.Stay.Ticks;
        var transit = run.Rules.Transit.Ticks;
        var placedTransit = placed.Rules.Transit.Ticks;
        foreach (var from in (ReadOnlySpan<long>)[placed.Arrival - placedTransit, placed.Departure])
        {
            var to = from + placedTransit;
            Block(row, _offsets[other], other, run, from, to + transit);
            Block(row, _offsets[other], other, run, from - transit - stay, to - stay);
        }
    }

    private void BlockBerth(ulong[] row, int other, RuleRun run, PlacedStay placed)
    {
        // Both stays are added, so each has to keep the turnaround of its own rules.
        var turnaround = Math.Max(run.Rules.Turnaround.Ticks, placed.Rules.Turnaround.Ticks);
        var earliest = placed.Arrival - turnaround - _options[other].Visit.Stay.Ticks;
        Block(row, _offsets[other] + _options[other].WordCount, other, run, earliest, placed.Departure + turnaround);
    }

    /// <summary>Blocks the options of the run that arrive strictly between the two moments.</summary>
    private void Block(ulong[] row, int offset, int call, RuleRun run, long after, long before)
    {
        var option = Math.Max(run.Start, _options[call].FirstFrom(after + 1));
        var end = Math.Min(run.End, _options[call].FirstFrom(before));
        while (option < end)
        {
            var word = option / ArrivalOptions.WordBits;
            var wordEnd = Math.Min(end, (word + 1) * ArrivalOptions.WordBits);
            var bits = ulong.MaxValue >> (ArrivalOptions.WordBits - (wordEnd - option));
            row[offset + word] |= bits << (option % ArrivalOptions.WordBits);
            option = wordEnd;
        }
    }

    private readonly record struct PlacedStay(long Arrival, long Departure, HarbourRules Rules);
}

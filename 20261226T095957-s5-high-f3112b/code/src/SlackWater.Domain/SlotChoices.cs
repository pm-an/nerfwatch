namespace SlackWater.Domain;

/// <summary>
/// Every slot each call could take beside the fixed stays, and which slots of the other calls it would then block.
/// Slots are numbered in steps after the requested arrival. Sets of slots are bit masks spread over <see cref="WordCount"/> words.
/// </summary>
internal sealed class SlotChoices
{
    public const int WordBits = 64;
    public const int SlotCount = (int)(HorizonTicks / StepTicks) + 1;
    public const int WordCount = (SlotCount + WordBits - 1) / WordBits;
    public const int LeftOutDelay = (int)(LeftOutTicks / StepTicks);
    private const long StepTicks = 5 * TimeSpan.TicksPerMinute;
    private const long HorizonTicks = 48 * TimeSpan.TicksPerHour;
    private const long LeftOutTicks = 4320 * TimeSpan.TicksPerMinute;
    private const int MasksPerWord = 2;

    private readonly HarbourState _state;
    private readonly IReadOnlyList<DayCall> _calls;
    private readonly RulePeriod[][] _rulePeriods;
    private readonly VisitPlanner _visitPlanner = new();

    public SlotChoices(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        _state = state;
        _calls = calls;
        _rulePeriods = [.. calls.Select(call => RulePeriods(call.Visit))];
        AllowedSlots = new ulong[calls.Count * BerthCount * WordCount];
        SlotsByCall = [.. Enumerable.Range(0, calls.Count).Select(AllowSlots)];
        BlockedSlots = new ulong[SlotsByCall.Sum(slots => slots.Length) * RowLength];
        RowsByCall = new int[calls.Count][];
        FillBlockedSlots();
    }

    public int CallCount => _calls.Count;

    public int BerthCount => _state.Berths.Count;

    /// <summary>The slots of a call that are valid at one berth or more, in ascending order.</summary>
    public int[][] SlotsByCall { get; }

    /// <summary>Per call and slot, where the row of that choice starts in <see cref="BlockedSlots"/>.</summary>
    public int[][] RowsByCall { get; }

    /// <summary>The valid slots per call and berth. <see cref="AllowedAt"/> gives the position of the first word.</summary>
    public ulong[] AllowedSlots { get; }

    /// <summary>
    /// One row per choice. At <see cref="BlockedAt"/> stands a mask of the slots of the other call that need the channel
    /// at the same time, followed by a mask of the slots that need the berth at the same time.
    /// </summary>
    public ulong[] BlockedSlots { get; }

    private int RowLength => CallCount * WordCount * MasksPerWord;

    public int Priority(int call) => _calls[call].Priority;

    public int AllowedAt(int call, int berth) => ((call * BerthCount) + berth) * WordCount;

    public static int BlockedAt(int call, int slot) => ((call * WordCount) + (slot / WordBits)) * MasksPerWord;

    public static bool Contains(ulong mask, int slot) => (mask >> (slot % WordBits) & 1) != 0;

    public bool IsAllowed(int call, int slot, int berth) => Contains(AllowedSlots[AllowedAt(call, berth) + (slot / WordBits)], slot);

    /// <summary>All berths, starting at the given one.</summary>
    public IEnumerable<int> BerthsFrom(int first) => Enumerable.Range(first, BerthCount).Select(berth => berth % BerthCount);

    public PlannedStay ToStay(int call, int slot, int berth) =>
        new(_calls[call].Visit.CallId, _state.Berths[berth].Code, Arrival(_calls[call].Visit, slot), _calls[call].Visit.Stay);

    private static DateTimeOffset Arrival(Visit visit, int slot) => visit.RequestedArrival.AddTicks(slot * StepTicks);

    private static int SlotsBefore(Visit visit, long ticks)
    {
        var wait = Math.Clamp(ticks - visit.RequestedArrival.UtcTicks, 0, HorizonTicks + 1);
        return (int)((wait + StepTicks - 1) / StepTicks);
    }

    private RulePeriod[] RulePeriods(Visit visit)
    {
        var versions = _state.Rules.OrderBy(rules => rules.ValidFrom).ToList();
        var starts = versions.Select(rules => SlotsBefore(visit, rules.ValidFrom.UtcTicks)).Append(SlotCount).ToList();
        return [.. versions
            .Select((rules, index) => new RulePeriod(starts[index], starts[index + 1], rules.Transit.Ticks, rules.Turnaround.Ticks))
            .Where(period => period.From < period.To)];
    }

    private int[] AllowSlots(int call)
    {
        var visit = _calls[call].Visit;
        var berths = Enumerable.Range(0, BerthCount).Where(berth => Fits(visit, berth)).ToList();
        return [.. Enumerable.Range(0, SlotCount).Where(slot => AllowSlot(call, slot, berths))];
    }

    private bool Fits(Visit visit, int berth) =>
        !Check(visit, 0, berth).Any(code => code is ViolationCodes.BerthLength or ViolationCodes.BerthPower);

    private bool AllowSlot(int call, int slot, List<int> berths)
    {
        var allowed = false;
        foreach (var berth in berths)
        {
            var broken = Check(_calls[call].Visit, slot, berth);
            if (broken.Any(code => code is not (ViolationCodes.BerthDepth or ViolationCodes.BerthOccupied)))
            {
                return false;
            }

            if (broken.Count == 0)
            {
                AllowedSlots[AllowedAt(call, berth) + (slot / WordBits)] |= 1UL << (slot % WordBits);
                allowed = true;
            }
        }

        return allowed;
    }

    private IReadOnlyList<string> Check(Visit visit, int slot, int berth) =>
        _visitPlanner.Check(_state, visit, _state.Berths[berth].Code, Arrival(visit, slot));

    private void FillBlockedSlots()
    {
        var row = 0;
        for (var call = 0; call < CallCount; call++)
        {
            RowsByCall[call] = new int[SlotCount];
            foreach (var slot in SlotsByCall[call])
            {
                RowsByCall[call][slot] = row;
                FillRow(row, call, slot);
                row += RowLength;
            }
        }
    }

    private void FillRow(int row, int call, int slot)
    {
        var arrival = Arrival(_calls[call].Visit, slot).UtcTicks;
        var departure = arrival + _calls[call].Visit.Stay.Ticks;
        var rules = Array.Find(_rulePeriods[call], period => slot < period.To);
        for (var other = 0; other < CallCount; other++)
        {
            var visit = _calls[other].Visit;
            var stay = visit.Stay.Ticks;
            var channel = row + BlockedAt(other, 0);
            foreach (var period in _rulePeriods[other])
            {
                var transits = rules.Transit + period.Transit;
                var turnaround = Math.Max(rules.Turnaround, period.Turnaround);
                Block(channel, visit, period, arrival - rules.Transit, arrival + period.Transit);
                Block(channel, visit, period, departure, departure + transits);
                Block(channel, visit, period, arrival - transits - stay, arrival - stay);
                Block(channel, visit, period, departure - period.Transit - stay, departure + rules.Transit - stay);
                Block(channel + 1, visit, period, arrival - turnaround - stay, departure + turnaround);
            }
        }
    }

    /// <summary>Blocks the slots of a rule period whose arrival lies strictly between two moments.</summary>
    private void Block(int position, Visit visit, RulePeriod period, long after, long before)
    {
        var from = Math.Max(period.From, SlotsBefore(visit, after + 1));
        var to = Math.Min(period.To, SlotsBefore(visit, before));
        while (from < to)
        {
            var word = from / WordBits;
            var end = Math.Min(to, (word + 1) * WordBits);
            BlockedSlots[position + (word * MasksPerWord)] |= ulong.MaxValue >> (WordBits - (end - from)) << (from % WordBits);
            from = end;
        }
    }

    private readonly record struct RulePeriod(int From, int To, long Transit, long Turnaround);
}

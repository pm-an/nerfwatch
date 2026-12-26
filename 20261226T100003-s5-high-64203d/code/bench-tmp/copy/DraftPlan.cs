using System.Numerics;

namespace SlackWater.Domain;

/// <summary>A valid plan that can be changed: where each call is placed and which channel time that takes.</summary>
internal sealed class DraftPlan
{
    private const int NotPlaced = -1;
    private const int SkipOneIn = 50;

    private readonly DayProblem _problem;
    private readonly ConflictTables _conflicts;
    private readonly int[] _berths;
    private readonly int[] _steps;
    private readonly int[] _variants;
    private readonly ulong[] _channel;
    private readonly ulong[] _occupied;

    public DraftPlan(DayProblem problem)
    {
        _problem = problem;
        _conflicts = problem.Conflicts;
        _berths = new int[problem.CallCount];
        _steps = new int[problem.CallCount];
        _variants = new int[problem.CallCount];
        _channel = new ulong[_conflicts.ClockCount * _conflicts.ClockWords];
        _occupied = new ulong[problem.BerthCount * DayProblem.WordCount];
        Array.Fill(_steps, NotPlaced);
        Cost = problem.Priorities.Sum() * DayProblem.LeaveOutSteps;
    }

    /// <summary>The cost of the plan, in steps of delay times priority.</summary>
    public int Cost { get; private set; }

    public bool IsPlaced(int call) => _steps[call] != NotPlaced;

    public int BerthOf(int call) => _berths[call];

    public int DelayOf(int call) => IsPlaced(call) ? _steps[call] : DayProblem.LeaveOutSteps;

    public void CopyFrom(DraftPlan other)
    {
        Array.Copy(other._berths, _berths, _berths.Length);
        Array.Copy(other._steps, _steps, _steps.Length);
        Array.Copy(other._variants, _variants, _variants.Length);
        Array.Copy(other._channel, _channel, _channel.Length);
        Cost = other.Cost;
    }

    public void Place(int call, Placement placement)
    {
        _berths[call] = placement.Berth;
        _steps[call] = placement.Step;
        _variants[call] = VariantAt(call, placement.Step);
        Cost -= (DayProblem.LeaveOutSteps - placement.Step) * _problem.Priorities[call];
        TakeChannel(call);
    }

    /// <summary>Removes the first <paramref name="count"/> of the calls, placed or not.</summary>
    public void Remove(int[] calls, int count)
    {
        for (var index = 0; index < count; index++)
        {
            var call = calls[index];
            Cost += (DayProblem.LeaveOutSteps - DelayOf(call)) * _problem.Priorities[call];
            _steps[call] = NotPlaced;
        }

        // Ticks can be taken by two ships at once, so the ticks of one ship cannot simply be released.
        Array.Clear(_channel);
        for (var call = 0; call < _steps.Length; call++)
        {
            if (_steps[call] != NotPlaced)
            {
                TakeChannel(call);
            }
        }
    }

    /// <summary>
    /// The earliest free slot up to and including the last step. With <paramref name="chance"/>, a free step
    /// is now and then passed over and the berth is drawn from the free ones; without it, the shortest berth wins.
    /// </summary>
    public Placement? FindSlot(int call, int lastStep, Random? chance)
    {
        for (var variant = _problem.FirstVariant[call]; ; variant++)
        {
            var last = Math.Min(lastStep, _conflicts.LastStep[variant]);
            if (_conflicts.FirstStep[variant] <= last && FindSlot(call, variant, last, chance) is { } slot)
            {
                return slot;
            }

            if (lastStep <= _conflicts.LastStep[variant])
            {
                return null;
            }
        }
    }

    /// <summary>Whether a placed call would have to move if another call took this slot.</summary>
    public bool IsInTheWay(int placed, int call, Placement slot)
    {
        var own = VariantAt(call, slot.Step);
        var other = _variants[placed];
        var pair = (own * _conflicts.VariantCount) + other;
        var difference = slot.Step - _steps[placed];
        return (_berths[placed] == slot.Berth && difference >= _conflicts.BerthFirst[pair] && difference <= _conflicts.BerthLast[pair])
            || IsTaken(own, _conflicts.InboundClock[other], _conflicts.InboundTick[other] - difference)
            || IsTaken(own, _conflicts.OutboundClock[other], _conflicts.OutboundTick[other] - difference);
    }

    public IReadOnlyList<PlannedStay> ToStays() =>
        [.. Enumerable.Range(0, _steps.Length).Where(IsPlaced).Select(call => _problem.ToStay(call, new Placement(_berths[call], _steps[call])))];

    private int VariantAt(int call, int step)
    {
        var variant = _problem.FirstVariant[call];
        while (_conflicts.LastStep[variant] < step)
        {
            variant++;
        }

        return variant;
    }

    private bool IsTaken(int variant, int clock, int tick)
    {
        var taken = _conflicts.Taken;
        var row = ((variant * _conflicts.ClockCount) + clock) * ConflictTables.TakenPerClock;
        return (tick >= taken[row] && tick <= taken[row + 1]) || (tick >= taken[row + 2] && tick <= taken[row + 3]);
    }

    private void TakeChannel(int call)
    {
        var taken = _conflicts.Taken;
        var words = _conflicts.ClockWords;
        var step = _steps[call];
        var row = _variants[call] * _conflicts.ClockCount * ConflictTables.TakenPerClock;
        for (var clock = 0; clock < _channel.Length; clock += words)
        {
            for (var end = row + ConflictTables.TakenPerClock; row < end; row += 2)
            {
                var first = Math.Max(0, taken[row] + step);
                var last = taken[row + 1] + step;
                if (first <= last)
                {
                    StepMask.Add(_channel, clock, first, last);
                }
            }
        }
    }

    private Placement? FindSlot(int call, int variant, int last, Random? chance)
    {
        var first = _conflicts.FirstStep[variant];
        var hasOccupied = false;
        for (var word = first / StepMask.WordBits; word <= last / StepMask.WordBits; word++)
        {
            var free = _problem.OpenAnywhere[(call * DayProblem.WordCount) + word];
            if (free != 0)
            {
                free &= StepMask.Within(word, first, last)
                    & ~(TakenTicks(_conflicts.InboundClock[variant], _conflicts.InboundTick[variant], word)
                        | TakenTicks(_conflicts.OutboundClock[variant], _conflicts.OutboundTick[variant], word));
            }

            if (free == 0)
            {
                continue;
            }

            if (!hasOccupied)
            {
                FillOccupied(variant, Math.Max(first, word * StepMask.WordBits), last);
                hasOccupied = true;
            }

            for (free &= OpenBerths(call, word); free != 0; free &= free - 1)
            {
                if (chance is null || chance.Next(SkipOneIn) != 0)
                {
                    var bit = BitOperations.TrailingZeroCount(free);
                    return new Placement(ChooseBerth(call, word, bit, chance), (word * StepMask.WordBits) + bit);
                }
            }
        }

        return null;
    }

    private ulong TakenTicks(int clock, int tick, int word)
    {
        var index = (clock * _conflicts.ClockWords) + (tick / StepMask.WordBits) + word;
        var shift = tick % StepMask.WordBits;

        // Two shifts, because a shift by the full 64 bits would do nothing.
        return (_channel[index] >> shift) | (_channel[index + 1] << 1 << (StepMask.WordBits - 1 - shift));
    }

    private void FillOccupied(int variant, int from, int to)
    {
        var steps = _steps;
        var berthFirst = _conflicts.BerthFirst;
        var berthLast = _conflicts.BerthLast;
        var row = variant * _conflicts.VariantCount;
        Array.Clear(_occupied);
        for (var other = 0; other < steps.Length; other++)
        {
            var step = steps[other];
            if (step == NotPlaced)
            {
                continue;
            }

            var pair = row + _variants[other];
            var first = Math.Max(from, berthFirst[pair] + step);
            var last = Math.Min(to, berthLast[pair] + step);
            if (first <= last)
            {
                StepMask.Add(_occupied, _berths[other] * DayProblem.WordCount, first, last);
            }
        }
    }

    private ulong OpenBerths(int call, int word)
    {
        var open = _problem.OpenSteps;
        var row = call * _occupied.Length;
        var free = 0UL;
        for (var index = word; index < _occupied.Length; index += DayProblem.WordCount)
        {
            free |= open[row + index] & ~_occupied[index];
        }

        return free;
    }

    private int ChooseBerth(int call, int word, int bit, Random? chance)
    {
        var open = _problem.OpenSteps;
        var row = call * _occupied.Length;
        var chosen = NotPlaced;
        var count = 0;
        for (var berth = 0; berth < _problem.BerthCount; berth++)
        {
            var index = (berth * DayProblem.WordCount) + word;
            if ((((open[row + index] & ~_occupied[index]) >> bit) & 1) == 0)
            {
                continue;
            }

            count++;
            if (count == 1 || (chance is not null && chance.Next(count) == 0))
            {
                chosen = berth;
            }
        }

        return chosen;
    }
}

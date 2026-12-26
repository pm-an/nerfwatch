using System.Numerics;

namespace SlackWater.Domain;

/// <summary>
/// A plan under change. A change starts at <see cref="Begin"/>. It lifts calls and settles each of them once, and it can be
/// rolled back.
/// </summary>
internal sealed class HarbourSchedule
{
    private const int None = -1;
    private const int WorkPerScan = 16;

    private readonly SlotChoices _choices;
    private readonly int[] _priorities;
    private readonly int[] _slots;
    private readonly int[] _berths;
    private readonly int[] _rows;
    private readonly int[] _settledRows;
    private readonly (int Call, int Slot, int Berth)[] _lifted;
    private readonly ulong[] _free;
    private readonly int[] _inTheWay;
    private long _costBefore;

    public HarbourSchedule(SlotChoices choices)
    {
        _choices = choices;
        _priorities = [.. Enumerable.Range(0, choices.CallCount).Select(choices.Priority)];
        _slots = NoneForEachCall();
        _berths = NoneForEachCall();
        _rows = NoneForEachCall();
        _settledRows = NoneForEachCall();
        _lifted = new (int, int, int)[choices.CallCount];
        _free = new ulong[choices.BerthCount];
        _inTheWay = new int[choices.BerthCount];
        Cost = _priorities.Sum(priority => (long)priority * SlotChoices.LeftOutDelay);
    }

    /// <summary>The sum of priority times delay in slots. A lifted call does not count until it is settled.</summary>
    public long Cost { get; private set; }

    public int LiftedCount { get; private set; }

    /// <summary>A measure of the processor time spent that is the same on every run.</summary>
    public long Work { get; private set; }

    public int Delay(int call) => _slots[call] == None ? SlotChoices.LeftOutDelay : _slots[call];

    public HarbourSchedule Copy()
    {
        var copy = new HarbourSchedule(_choices) { Cost = Cost };
        for (var call = 0; call < _slots.Length; call++)
        {
            copy.Put(call, _slots[call], _berths[call]);
        }

        return copy;
    }

    public IReadOnlyList<PlannedStay> ToStays() =>
        [.. Enumerable.Range(0, _slots.Length)
            .Where(call => _slots[call] != None)
            .Select(call => _choices.ToStay(call, _slots[call], _berths[call]))];

    public void Begin()
    {
        for (var index = 0; index < LiftedCount; index++)
        {
            _settledRows[_lifted[index].Call] = None;
        }

        LiftedCount = 0;
        _costBefore = Cost;
    }

    public void Rollback()
    {
        for (var index = 0; index < LiftedCount; index++)
        {
            var (call, slot, berth) = _lifted[index];
            Put(call, slot, berth);
        }

        Cost = _costBefore;
    }

    public void Lift(int call)
    {
        _lifted[LiftedCount++] = (call, _slots[call], _berths[call]);
        Cost -= (long)Delay(call) * _priorities[call];
        _rows[call] = None;
    }

    /// <summary>Lifts every call not settled in this change that the given choice would block.</summary>
    public void LiftConflicts(int call, int slot, int berth)
    {
        var blocked = _choices.BlockedSlots;
        var row = _choices.RowsByCall[call][slot];
        for (var other = 0; other < _rows.Length; other++)
        {
            if (_rows[other] == None || _settledRows[other] != None)
            {
                continue;
            }

            var position = row + SlotChoices.BlockedAt(other, _slots[other]);
            var mask = _berths[other] == berth ? blocked[position] | blocked[position + 1] : blocked[position];
            if (SlotChoices.Contains(mask, _slots[other]))
            {
                Lift(other);
            }
        }

        Work += _rows.Length + WorkPerScan;
    }

    public void Settle(int call, int slot, int berth)
    {
        Put(call, slot, berth);
        _settledRows[call] = _rows[call];
        Cost += (long)Delay(call) * _priorities[call];
    }

    public void LeaveOut(int call) => Settle(call, None, None);

    /// <summary>The call lifted at the given position, after it changed places with a later one.</summary>
    public (int Call, int Slot, int Berth) TakeLifted(int position, int later)
    {
        (_lifted[position], _lifted[later]) = (_lifted[later], _lifted[position]);
        return _lifted[position];
    }

    /// <summary>The position, from the given one, of the lifted call that had the least delay.</summary>
    public int EarliestLifted(int position)
    {
        var earliest = position;
        for (var index = position + 1; index < LiftedCount; index++)
        {
            if (_lifted[index].Slot < _lifted[earliest].Slot)
            {
                earliest = index;
            }
        }

        return earliest;
    }

    /// <summary>The allowed berth where the calls that need the berth at the same time have the lowest priority in total.</summary>
    public int QuietestBerth(int call, int slot, int firstBerth)
    {
        Array.Clear(_inTheWay);
        var blocked = _choices.BlockedSlots;
        var row = _choices.RowsByCall[call][slot];
        for (var other = 0; other < _rows.Length; other++)
        {
            if (_rows[other] == None)
            {
                continue;
            }

            var position = row + SlotChoices.BlockedAt(other, _slots[other]);
            if (SlotChoices.Contains(blocked[position + 1] & ~blocked[position], _slots[other]))
            {
                _inTheWay[_berths[other]] += _priorities[other];
            }
        }

        Work += _rows.Length + WorkPerScan;
        return _choices.BerthsFrom(firstBerth)
            .Where(berth => _choices.IsAllowed(call, slot, berth))
            .MinBy(berth => _inTheWay[berth]);
    }

    /// <summary>The first slot that is free beside all placed calls, or null when none keeps the cost within the limit.</summary>
    public (int Slot, int Berth)? FirstFree(int call, int firstBerth, double limit)
    {
        var lastWord = LatestSlot(call, limit) / SlotChoices.WordBits;
        for (var word = _choices.SlotsByCall[call][0] / SlotChoices.WordBits; word <= lastWord; word++)
        {
            FindFree(call, word, _rows);
            var firstBit = SlotChoices.WordBits;
            var freeBerth = None;
            for (var index = 0; index < _free.Length; index++)
            {
                var berth = (firstBerth + index) % _free.Length;
                var bit = BitOperations.TrailingZeroCount(_free[berth]);
                if (bit < firstBit)
                {
                    (firstBit, freeBerth) = (bit, berth);
                }
            }

            if (freeBerth != None)
            {
                return ((word * SlotChoices.WordBits) + firstBit, freeBerth);
            }
        }

        return null;
    }

    /// <summary>
    /// The first slot from the given one that no settled call blocks, or null when none keeps the cost within the limit.
    /// </summary>
    public int? FirstUnsettled(int call, int slot, int berth, double limit)
    {
        var wanted = ulong.MaxValue << (slot % SlotChoices.WordBits);
        var lastWord = LatestSlot(call, limit) / SlotChoices.WordBits;
        for (var word = slot / SlotChoices.WordBits; word <= lastWord; word++)
        {
            FindFree(call, word, _settledRows);
            var free = _free[berth] & wanted;
            if (free != 0)
            {
                return (word * SlotChoices.WordBits) + BitOperations.TrailingZeroCount(free);
            }

            wanted = ulong.MaxValue;
        }

        return null;
    }

    /// <summary>The earliest slot a call can reach from a free one without passing a slot that is not free.</summary>
    public int SlideForward(int call, int slot, int berth)
    {
        var passed = ulong.MaxValue >> (SlotChoices.WordBits - 1 - (slot % SlotChoices.WordBits));
        for (var word = slot / SlotChoices.WordBits; word >= 0; word--)
        {
            FindFree(call, word, _rows);
            var obstacles = ~_free[berth] & passed;
            if (obstacles != 0)
            {
                return ((word + 1) * SlotChoices.WordBits) - BitOperations.LeadingZeroCount(obstacles);
            }

            passed = ulong.MaxValue;
        }

        return 0;
    }

    private int LatestSlot(int call, double limit) =>
        (int)Math.Min((limit - Cost) / _priorities[call], SlotChoices.SlotCount - 1);

    private int[] NoneForEachCall() => [.. Enumerable.Repeat(None, _choices.CallCount)];

    private void Put(int call, int slot, int berth)
    {
        _slots[call] = slot;
        _berths[call] = berth;
        _rows[call] = slot == None ? None : _choices.RowsByCall[call][slot];
    }

    /// <summary>Finds the slots of one word that are free per berth beside the choices with the given rows.</summary>
    private void FindFree(int call, int word, int[] rows)
    {
        var free = _free;
        var allowed = 0UL;
        for (var berth = 0; berth < free.Length; berth++)
        {
            free[berth] = _choices.AllowedSlots[_choices.AllowedAt(call, berth) + word];
            allowed |= free[berth];
        }

        Work += WorkPerScan;
        if (allowed == 0)
        {
            return;
        }

        var blocked = _choices.BlockedSlots;
        var berths = _berths;
        var channel = 0UL;
        var offset = SlotChoices.BlockedAt(call, word * SlotChoices.WordBits);
        for (var other = 0; other < rows.Length; other++)
        {
            if (rows[other] != None)
            {
                var position = rows[other] + offset;
                channel |= blocked[position];
                free[berths[other]] &= ~blocked[position + 1];
            }
        }

        for (var berth = 0; berth < free.Length; berth++)
        {
            free[berth] &= ~channel;
        }

        Work += rows.Length;
    }
}

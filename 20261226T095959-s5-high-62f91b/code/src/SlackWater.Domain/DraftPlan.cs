using System.Numerics;

namespace SlackWater.Domain;

/// <summary>A valid plan for some of the calls. The others are left out for now.</summary>
internal sealed class DraftPlan
{
    private const int WordEffort = 5;

    private readonly ArrivalOptions[] _options;
    private readonly ConflictTable _conflicts;
    private readonly Effort _effort;
    private readonly ulong[]?[] _blockedBy;
    private readonly int[] _option;
    private readonly int[] _berth;
    private readonly ulong[] _free;

    public DraftPlan(ArrivalOptions[] options, int berthCount, ConflictTable conflicts, Effort effort)
    {
        _options = options;
        _conflicts = conflicts;
        _effort = effort;
        _blockedBy = new ulong[]?[options.Length];
        _option = new int[options.Length];
        _berth = new int[options.Length];
        _free = new ulong[berthCount];
    }

    public bool IsPlaced(int call) => _blockedBy[call] is not null;

    public bool IsLate(int call) => !IsPlaced(call) || _option[call] > 0;

    public int BerthOf(int call) => _berth[call];

    public long ArrivalOf(int call) => _options[call].ArrivalOf(_option[call]);

    public void Remove(int call) => _blockedBy[call] = null;

    public int CostOf(int call) =>
        IsPlaced(call) ? _options[call].CostOf(_option[call]) : _options[call].LeftOutCost;

    public void CopyFrom(DraftPlan other)
    {
        Array.Copy(other._blockedBy, _blockedBy, _blockedBy.Length);
        Array.Copy(other._option, _option, _option.Length);
        Array.Copy(other._berth, _berth, _berth.Length);
    }

    /// <summary>Places the call at its first free arrival, at the first berth in order.</summary>
    public void PlaceFirst(int call) => Place(call, null, 0);

    /// <summary>Places the call at its first free arrival, at any berth free then. Passes over an arrival now and then.</summary>
    public void PlaceLoosely(int call, Random random, double skipChance) => Place(call, random, skipChance);

    public IReadOnlyList<PlannedStay> ToStays(Berth[] berths) =>
        [.. Enumerable.Range(0, _options.Length)
            .Where(IsPlaced)
            .Select(call => new PlannedStay(
                _options[call].Visit.CallId, berths[_berth[call]].Code, new DateTimeOffset(ArrivalOf(call), TimeSpan.Zero), _options[call].Visit.Stay))];

    private void Place(int call, Random? random, double skipChance)
    {
        for (var word = 0; word < _options[call].WordCount; word++)
        {
            var free = FindFree(call, word);
            while (free != 0)
            {
                var bit = BitOperations.TrailingZeroCount(free);
                free &= free - 1;
                if (random is not null && random.NextDouble() < skipChance)
                {
                    continue;
                }

                _option[call] = (word * ArrivalOptions.WordBits) + bit;
                _berth[call] = PickBerth(1UL << bit, random);
                _blockedBy[call] = _conflicts.RowOf(call, _option[call]);
                return;
            }
        }
    }

    /// <summary>Fills the free options per berth for one word and returns those free at any berth.</summary>
    private ulong FindFree(int call, int word)
    {
        _effort.Spend(_options.Length + WordEffort);
        var options = _options[call];
        var channelWord = _conflicts.OffsetOf(call) + word;
        var berthWord = channelWord + options.WordCount;
        // This loop takes most of the time, and a Debug build reads a local faster than a field.
        var blockedBy = _blockedBy;
        var berths = _berth;
        var free = _free;
        Array.Clear(free);
        var channel = 0UL;
        for (var other = 0; other < blockedBy.Length; other++)
        {
            var blocked = blockedBy[other];
            if (blocked is not null)
            {
                channel |= blocked[channelWord];
                free[berths[other]] |= blocked[berthWord];
            }
        }

        var any = 0UL;
        for (var berth = 0; berth < free.Length; berth++)
        {
            free[berth] = options.FitsAt(berth, word) & ~(channel | free[berth]);
            any |= free[berth];
        }

        return any;
    }

    private int PickBerth(ulong bit, Random? random)
    {
        var picked = -1;
        var candidates = 0;
        for (var berth = 0; berth < _free.Length; berth++)
        {
            if ((_free[berth] & bit) == 0)
            {
                continue;
            }

            candidates++;
            if (picked < 0 || random?.Next(candidates) == 0)
            {
                picked = berth;
            }
        }

        return picked;
    }
}

namespace SlackWater.Domain;

/// <summary>A day plan under construction. It can only hold calls that do not get in each other's way.</summary>
internal sealed class DaySchedule
{
    private const double SkipChance = 0.02;

    private readonly DayPlanModel _model;
    private readonly Random _random;
    private readonly Placement[] _placements;
    private readonly List<Placement>[] _atBerth;
    private readonly StepSet[] _blockedEnds;
    private readonly StepSet _open = new(ArrivalGrid.Count);

    public DaySchedule(DayPlanModel model, Random random)
    {
        _model = model;
        _random = random;
        _placements = new Placement[model.Calls.Count];
        _atBerth = [.. model.Berths.Select(_ => new List<Placement>())];
        _blockedEnds = [.. Enumerable.Range(0, model.GridCount).Select(_ => new StepSet(model.GridSteps))];
    }

    public ReadOnlySpan<Placement> Placements => _placements;

    /// <summary>The work done so far, in units that take about equally long. It is the same in every run.</summary>
    public long Effort { get; private set; }

    public void TakeOut(ReadOnlySpan<int> calls)
    {
        foreach (var call in calls)
        {
            _placements[call] = default;
        }

        foreach (var ends in _blockedEnds)
        {
            ends.Clear();
        }

        foreach (var placements in _atBerth)
        {
            placements.Clear();
        }

        foreach (var placement in _placements)
        {
            Block(placement);
        }

        Effort += 2 * _placements.Length;
    }

    /// <summary>
    /// Puts a call that is left out at its earliest free arrival, at the first berth that has it.
    /// With skipping, a free arrival is sometimes passed over, so that a search also meets plans that wait on purpose.
    /// </summary>
    public bool TryPlace(int call, bool withSkipping)
    {
        foreach (var variant in _model.Variants[call])
        {
            var earliest = FindEarliest(variant, withSkipping);
            if (earliest.Variant is not null)
            {
                _placements[call] = earliest;
                Block(earliest);
                return true;
            }
        }

        return false;
    }

    public void Restore(ReadOnlySpan<Placement> placements) => placements.CopyTo(_placements);

    private Placement FindEarliest(CallVariant variant, bool withSkipping)
    {
        Effort += 2;
        _open.Clear();
        _open.Add(variant.Arrivals);
        _open.RemoveAll(_blockedEnds[variant.EntryEnd.Grid], variant.EntryEnd.Step);
        _open.RemoveAll(_blockedEnds[variant.ExitEnd.Grid], variant.ExitEnd.Step);

        var earliest = new Placement(null, 0, ArrivalGrid.Count);
        for (var berth = 0; berth < _atBerth.Length; berth++)
        {
            if (FindFree(variant, berth, earliest.Step, withSkipping) is { } step)
            {
                earliest = new Placement(variant, berth, step);
            }
        }

        return earliest;
    }

    private int? FindFree(CallVariant variant, int berth, int before, bool withSkipping)
    {
        var allowed = _model.FreeArrivals[variant.Call][berth];
        var step = allowed.FirstShared(_open, 0);
        while (step < before)
        {
            var blockedUntil = FindBlockedUntil(variant, berth, step.Value);
            if (blockedUntil is null && !(withSkipping && _random.NextDouble() < SkipChance))
            {
                return step;
            }

            step = allowed.FirstShared(_open, (blockedUntil ?? step.Value) + 1);
        }

        return null;
    }

    private int? FindBlockedUntil(CallVariant variant, int berth, int step)
    {
        foreach (var other in _atBerth[berth])
        {
            var blocked = other.Variant!.BlockedArrivals[variant.Id].From(other.Step);
            if (blocked.Contains(step))
            {
                return blocked.Last;
            }
        }

        return null;
    }

    private void Block(Placement placement)
    {
        if (placement.Variant is not { } variant)
        {
            return;
        }

        Effort += _blockedEnds.Length;
        _atBerth[placement.Berth].Add(placement);
        for (var grid = 0; grid < _blockedEnds.Length; grid++)
        {
            var (entry, exit) = variant.BlockedEnds[grid];
            _blockedEnds[grid].Add(entry.From(placement.Step));
            _blockedEnds[grid].Add(exit.From(placement.Step));
        }
    }
}

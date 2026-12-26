namespace SlackWater.Domain;

/// <summary>
/// Simulated annealing over complete plans: several searches from an empty plan, then one that continues from the best of them.
/// The effort is a fixed number of placements instead of a time, so that the same input always gives the same plan.
/// </summary>
internal sealed class DaySearch
{
    private const int Seed = 1;
    private const int FreshSearches = 3;
    private const int PlacementsPerSearch = 1_000_000;
    private const double FreshHeat = 3000;
    private const double PolishHeat = 2000;
    private const double FinalHeat = 150;

    private readonly Random _random = new(Seed);
    private readonly PlanChange _change;
    private readonly DaySchedule _empty;
    private readonly DaySchedule _current;
    private readonly DaySchedule _trial;
    private readonly DaySchedule _best;

    public DaySearch(IReadOnlyList<PlaceableCall> calls, int berthCount)
    {
        _change = new PlanChange(calls, _random);
        _empty = new DaySchedule(calls, berthCount);
        _current = new DaySchedule(calls, berthCount);
        _trial = new DaySchedule(calls, berthCount);
        _best = new DaySchedule(calls, berthCount);
    }

    public DaySchedule Run()
    {
        for (var search = 0; search < FreshSearches; search++)
        {
            Anneal(_empty, FreshHeat);
        }

        Anneal(_best, PolishHeat);
        return _best;
    }

    private void Anneal(DaySchedule start, double startHeat)
    {
        _current.CopyFrom(start);
        _trial.CopyFrom(start);
        var placements = 0;
        while (placements < PlacementsPerSearch && _best.Cost > _best.LowestCost)
        {
            var heat = startHeat * Math.Pow(FinalHeat / startHeat, (double)placements / PlacementsPerSearch);
            _change.RemoveSome(_trial);
            var costLimit = _current.Cost - (heat * Math.Log(_random.NextDouble()));
            placements += 1 + _change.PlaceRemoved(_trial, costLimit);
            if (_trial.Cost >= costLimit)
            {
                _trial.CopyFrom(_current);
                continue;
            }

            _current.CopyFrom(_trial);
            if (_current.Cost < _best.Cost)
            {
                _best.CopyFrom(_current);
            }
        }
    }
}

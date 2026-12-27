namespace SlackWater.Domain.DayPlanning;

/// <summary>
/// Simulated annealing: takes a few ships out of the plan, puts them back in another order and keeps the result
/// when it is better, or not too much worse while the search is still hot. The amount of work depends only on the
/// number of calls and the random numbers have a fixed seed, so the same harbour always gets the same plan.
/// </summary>
internal sealed class DayPlanSearch
{
    private const int Seed = 1;
    private const int RoundsPerCandidate = 6000;
    private const int MaxRoundsTimesCandidates = 9_600_000;
    private const double HottestCost = 3000;
    private const double ColdestCost = 30;
    private const double ClaimChance = 0.4;
    private const double SkipChance = 0.1;
    private const int MaxSkips = 5;
    private const int MaxNeighbours = 7;
    private const int NeighbourDraws = 4;
    private const int ClaimDraws = 8;
    private const int EvictionCost = 2000;

    private readonly Candidate[] _candidates;
    private readonly int _berthCount;
    private readonly DayPlanDraft _draft;
    private readonly Random _random = new(Seed);
    private readonly List<(int Candidate, Placement? Before)> _moved = [];
    private readonly int[] _waiting;
    private readonly double[] _turns;
    private int _waitingCount;
    private Placement[] _best = [];
    private long _bestCost;

    public DayPlanSearch(DayPlanProblem problem)
    {
        _candidates = problem.Candidates;
        _berthCount = problem.Berths.Length;
        _draft = new DayPlanDraft(problem);
        _waiting = new int[_candidates.Length];
        _turns = new double[_candidates.Length];
    }

    public IReadOnlyList<Placement> Run()
    {
        var count = _candidates.Length;
        foreach (var candidate in Enumerable.Range(0, count).OrderBy(index => _candidates[index].Visit.RequestedArrival))
        {
            _draft.PlaceFirst(candidate, 0, 0);
        }

        KeepBest();
        var lowestCost = _candidates.Sum(candidate => candidate.LowestCost);
        var rounds = Math.Min(RoundsPerCandidate * (long)count, MaxRoundsTimesCandidates / Math.Max(1, count));
        for (var round = 0L; round < rounds && _bestCost > lowestCost; round++)
        {
            var heat = HottestCost * Math.Pow(ColdestCost / HottestCost, (double)round / rounds);
            Rearrange(_draft.Cost - (heat * Math.Log(1 - _random.NextDouble())));
            if (_draft.Cost < _bestCost)
            {
                KeepBest();
            }
        }

        return _best;
    }

    private void KeepBest()
    {
        _best = [.. _draft.Placements];
        _bestCost = _draft.Cost;
    }

    private void Rearrange(double maxCost)
    {
        _moved.Clear();
        _waitingCount = 0;
        var candidate = DrawCostlyCandidate();
        if (_random.NextDouble() < ClaimChance && DrawEarlierPlacement(candidate) is { } claim)
        {
            Claim(claim);
        }
        else
        {
            TakeOutAround(candidate);
        }

        OrderWaiting();
        if (!PlaceWaiting(maxCost))
        {
            Undo();
        }
    }

    private int DrawCostlyCandidate()
    {
        var (one, other) = (_random.Next(_candidates.Length), _random.Next(_candidates.Length));
        return AvoidableCost(one) >= AvoidableCost(other) ? one : other;
    }

    private long AvoidableCost(int candidate) => _draft.CostOf(candidate) - _candidates[candidate].LowestCost;

    /// <summary>Draws some earlier places for a candidate and prefers one that is cheap and sends few others away.</summary>
    private Placement? DrawEarlierPlacement(int candidate)
    {
        var currentStep = _draft.PlacementOf(candidate)?.Step ?? SearchWindow.StepCount;
        var bestValue = double.MaxValue;
        Placement? best = null;
        for (var draw = 0; draw < ClaimDraws; draw++)
        {
            var berth = _random.Next(_berthCount);
            var from = (int)(currentStep * _random.NextDouble() * _random.NextDouble());
            if (StepSet.FirstFrom(_candidates[candidate].OpenSteps, berth * StepSet.WordCount, from) is not { } step || step >= currentStep)
            {
                continue;
            }

            var placement = new Placement(candidate, berth, step);
            var value = CostOfClaiming(placement) * _random.NextDouble();
            if (value < bestValue)
            {
                (best, bestValue) = (placement, value);
            }
        }

        return best;
    }

    private long CostOfClaiming(Placement placement)
    {
        var cost = _candidates[placement.Candidate].CostAt(placement.Step);
        for (var other = 0; other < _candidates.Length; other++)
        {
            if (other != placement.Candidate && _draft.Blocks(other, placement))
            {
                cost += _candidates[other].Call.Priority * EvictionCost;
            }
        }

        return cost;
    }

    /// <summary>Puts a candidate where it wants to be and takes out everyone in its way.</summary>
    private void Claim(Placement placement)
    {
        TakeOut(placement.Candidate);
        _waitingCount = 0;
        for (var other = 0; other < _candidates.Length; other++)
        {
            if (_draft.Blocks(other, placement))
            {
                TakeOut(other);
            }
        }

        _draft.Place(placement);
    }

    /// <summary>Takes out a candidate and some that arrive or leave around a moment at which it could arrive.</summary>
    private void TakeOutAround(int candidate)
    {
        var latestStep = _draft.PlacementOf(candidate)?.Step ?? SearchWindow.StepCount;
        var step = _random.Next(2) == 0 ? latestStep : _random.Next(latestStep + 1);
        var moment = SearchWindow.ArrivalAt(_candidates[candidate].Visit, step);
        TakeOut(candidate);
        for (var neighbours = _random.Next(1, MaxNeighbours + 1); neighbours > 0; neighbours--)
        {
            var nearest = -1;
            var nearestDistance = long.MaxValue;
            for (var draw = 0; draw < NeighbourDraws; draw++)
            {
                var other = _random.Next(_candidates.Length);
                var distance = DistanceTo(other, moment);
                if (distance < nearestDistance && !IsWaiting(other))
                {
                    (nearest, nearestDistance) = (other, distance);
                }
            }

            if (nearest >= 0)
            {
                TakeOut(nearest);
            }
        }
    }

    private long DistanceTo(int candidate, long moment)
    {
        var visit = _candidates[candidate].Visit;
        var arrival = SearchWindow.ArrivalAt(visit, _draft.PlacementOf(candidate)?.Step ?? 0);
        return Math.Min(Math.Abs(arrival - moment), Math.Abs(arrival + visit.Stay.Ticks - moment));
    }

    private bool IsWaiting(int candidate) => Array.IndexOf(_waiting, candidate, 0, _waitingCount) >= 0;

    private void TakeOut(int candidate)
    {
        _moved.Add((candidate, _draft.PlacementOf(candidate)));
        _waiting[_waitingCount++] = candidate;
        _draft.Remove(candidate);
    }

    /// <summary>No single order is best for every harbour, so each round draws one of four.</summary>
    private void OrderWaiting()
    {
        var order = _random.Next(4);
        for (var index = 0; index < _waitingCount; index++)
        {
            var call = _candidates[_waiting[index]].Call;
            _turns[index] = order switch
            {
                0 => _random.NextDouble(),
                1 => _random.NextDouble() - call.Priority,
                2 => call.Visit.RequestedArrival.UtcTicks,
                _ => call.Visit.Stay.Ticks / (double)call.Priority,
            };
        }

        Array.Sort(_turns, _waiting, 0, _waitingCount);
    }

    /// <summary>Places the waiting candidates one by one. Gives up as soon as the plan must cost more than allowed.</summary>
    private bool PlaceWaiting(double maxCost)
    {
        var lowestCost = _draft.Cost;
        for (var index = 0; index < _waitingCount; index++)
        {
            var candidate = _candidates[_waiting[index]];
            lowestCost += candidate.LowestCost - candidate.LeftOutCost;
        }

        for (var index = 0; index < _waitingCount && lowestCost <= maxCost; index++)
        {
            var candidate = _waiting[index];
            var skips = _random.NextDouble() < SkipChance ? _random.Next(1, MaxSkips + 1) : 0;
            _draft.PlaceFirst(candidate, _random.Next(_berthCount), skips);
            lowestCost += AvoidableCost(candidate);
        }

        return lowestCost <= maxCost;
    }

    private void Undo()
    {
        foreach (var (candidate, _) in _moved)
        {
            _draft.Remove(candidate);
        }

        foreach (var (_, before) in _moved)
        {
            if (before is { } placement)
            {
                _draft.Place(placement);
            }
        }
    }
}

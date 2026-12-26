using System.Numerics;

namespace SlackWater.Domain;

/// <summary>
/// Looks for a cheap plan by taking a few related ships out and putting them back in another order, again and again.
/// A worse plan is sometimes kept, ever less often, so that the search does not stay in the first good plan (simulated annealing).
/// The amount of work is counted, not timed, so that the same input gives the same plan.
/// </summary>
public sealed class PlanSearch
{
    public static int Seed = 1;
    public static long WorkLimit = 220_000_000;
    public static int ChangeOverhead = 50;
    public static int SlotOverhead = 20;
    public static double FirstTemperature = 500;
    public static double LastTemperature = 40;
    public static int ClaimPercent = 30;
    public static int RetryPercent = 30;
    public static int MostExtraRemovals = 11;
    public static int NearbyNoise = 30;
    public static int MustGo = -1;
    public static int OtherBerth = 100_000;
    public static int MustStay = int.MaxValue;

    private readonly DayProblem _problem;
    private readonly Random _random = new(Seed);
    private readonly int[] _earliest;
    private readonly int[] _ranked;
    private readonly int[] _ranks;
    private readonly int[] _removed;
    public static long Iterations;
    private DraftPlan _current;
    private DraftPlan _candidate;
    private long _work;

    internal PlanSearch(DayProblem problem)
    {
        _problem = problem;
        _current = new DraftPlan(problem);
        _candidate = new DraftPlan(problem);
        _earliest = [.. Enumerable.Range(0, problem.CallCount)
            .Select(call => _current.FindSlot(call, DayProblem.StepCount - 1, null)?.Step ?? DayProblem.LeaveOutSteps)];
        _ranked = new int[problem.CallCount];
        _ranks = new int[problem.CallCount];
        _removed = new int[problem.CallCount];
    }

    internal DraftPlan Run()
    {
        PlaceInOrderOfRequest();
        var best = new DraftPlan(_problem);
        best.CopyFrom(_current);
        var cheapest = Enumerable.Range(0, _problem.CallCount).Sum(call => _earliest[call] * _problem.Priorities[call]);
        while (_work < WorkLimit && best.Cost > cheapest)
        {
            Iterations++;
            var temperature = FirstTemperature * Math.Pow(LastTemperature / FirstTemperature, (double)_work / WorkLimit);
            var limit = _current.Cost - (temperature * Math.Log(1 - _random.NextDouble()));
            if (!TryChange(limit))
            {
                continue;
            }

            (_current, _candidate) = (_candidate, _current);
            if (_current.Cost < best.Cost)
            {
                best.CopyFrom(_current);
            }
        }

        return best;
    }

    private void PlaceInOrderOfRequest()
    {
        foreach (var call in Enumerable.Range(0, _problem.CallCount).OrderBy(call => _problem.RequestSteps[call]))
        {
            if (_current.FindSlot(call, DayProblem.StepCount - 1, null) is { } slot)
            {
                _current.Place(call, slot);
            }
        }
    }

    /// <summary>Makes the candidate a changed copy of the current plan. False when it does not get below the limit.</summary>
    private bool TryChange(double limit)
    {
        _work += _problem.CallCount + ChangeOverhead;
        var claimant = _random.Next(_problem.CallCount);
        Placement? claim = null;
        if (_random.Next(100) < ClaimPercent)
        {
            claim = DrawEarlierSlot(claimant);
            if (claim is null)
            {
                return false;
            }
        }

        var count = claim is { } wanted ? ChooseForClaim(claimant, wanted) : ChooseRelated(claimant);
        _candidate.CopyFrom(_current);
        _candidate.Remove(_removed, count);
        _work += 2 * _problem.CallCount * _problem.Conflicts.ClockCount;
        OrderRemoved(count);
        if (claim is { } slot)
        {
            _candidate.Place(claimant, slot);
        }

        return TryPutBack(count, limit);
    }

    private bool TryPutBack(int count, double limit)
    {
        // Every ship still to be put back counts with its earliest slot, so that a hopeless change ends early.
        var bound = _candidate.Cost;
        for (var index = 0; index < count; index++)
        {
            bound -= _candidate.IsPlaced(_removed[index]) ? 0 : ExtraCost(_removed[index]);
        }

        for (var index = 0; index < count && bound < limit; index++)
        {
            var call = _removed[index];
            if (_candidate.IsPlaced(call))
            {
                continue;
            }

            var priority = _problem.Priorities[call];
            var lastStep = Math.Min(DayProblem.StepCount - 1, _earliest[call] + ((limit - bound) / priority));
            _work += _problem.CallCount + SlotOverhead;
            if (_candidate.FindSlot(call, (int)lastStep, _random) is { } slot)
            {
                _candidate.Place(call, slot);
            }

            bound += ExtraCost(call);
        }

        return bound < limit;
    }

    private int ExtraCost(int call) => (_candidate.DelayOf(call) - _earliest[call]) * _problem.Priorities[call];

    /// <summary>A random slot, before the present one, that is open when the other added ships make way.</summary>
    private Placement? DrawEarlierSlot(int call)
    {
        var end = Math.Min(DayProblem.StepCount, _current.DelayOf(call));
        if (end == 0)
        {
            return null;
        }

        var berth = _random.Next(_problem.BerthCount);
        var row = ((call * _problem.BerthCount) + berth) * DayProblem.WordCount;
        var from = _random.Next(end);
        for (var word = from / StepMask.WordBits; word <= (end - 1) / StepMask.WordBits; word++)
        {
            var open = _problem.OpenSteps[row + word] & StepMask.Within(word, from, end - 1);
            if (open != 0)
            {
                return new Placement(berth, (word * StepMask.WordBits) + BitOperations.TrailingZeroCount(open));
            }
        }

        return null;
    }

    /// <summary>Chooses the claimant, every ship in the way of its slot and some ships close to it.</summary>
    private int ChooseForClaim(int claimant, Placement slot)
    {
        var moment = _problem.RequestSteps[claimant] + slot.Step;
        for (var call = 0; call < _ranks.Length; call++)
        {
            _ranks[call] = call == claimant ? MustGo
                : !_current.IsPlaced(call) ? RankLeftOut()
                : _current.IsInTheWay(call, claimant, slot) ? MustGo
                : StepsBetween(call, moment) + _random.Next(NearbyNoise);
        }

        return TakeLowestRanks();
    }

    /// <summary>Chooses ships at random, close in time to one ship, or close in time at its berth.</summary>
    private int ChooseRelated(int centre)
    {
        var kind = _random.Next(3);
        var moment = ArrivalStep(centre);
        for (var call = 0; call < _ranks.Length; call++)
        {
            _ranks[call] = !_current.IsPlaced(call) ? RankLeftOut()
                : kind == 0 ? _random.Next()
                : StepsBetween(call, moment) + _random.Next(NearbyNoise)
                    + (kind == 1 && _current.BerthOf(call) != _current.BerthOf(centre) ? OtherBerth : 0);
        }

        return TakeLowestRanks();
    }

    private int RankLeftOut() => _random.Next(100) < RetryPercent ? MustGo : MustStay;

    private int ArrivalStep(int call) => _problem.RequestSteps[call] + (_current.IsPlaced(call) ? _current.DelayOf(call) : 0);

    private int StepsBetween(int call, int moment)
    {
        var arrival = ArrivalStep(call);
        return Math.Min(Math.Abs(arrival - moment), Math.Abs(arrival + _problem.StaySteps[call] - moment));
    }

    private int TakeLowestRanks()
    {
        for (var call = 0; call < _ranked.Length; call++)
        {
            _ranked[call] = call;
        }

        Array.Sort(_ranks, _ranked);
        var count = 0;
        var extra = _random.Next(MostExtraRemovals + 1);
        while (count < _ranks.Length && _ranks[count] != MustStay && (_ranks[count] == MustGo || extra-- > 0))
        {
            count++;
        }

        Array.Copy(_ranked, _removed, count);
        return count;
    }

    /// <summary>Puts the removed ships in random order, roughly by priority or roughly by requested arrival.</summary>
    private void OrderRemoved(int count)
    {
        var kind = _random.Next(3);
        for (var index = 0; index < count; index++)
        {
            var call = _removed[index];
            _ranks[index] = kind switch
            {
                0 => _random.Next(),
                1 => _random.Next(150) - (_problem.Priorities[call] * 100),
                _ => _random.Next(30) + _problem.RequestSteps[call],
            };
        }

        Array.Sort(_ranks, _removed, 0, count);
    }
}

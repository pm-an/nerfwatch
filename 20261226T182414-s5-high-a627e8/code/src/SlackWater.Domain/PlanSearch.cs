namespace SlackWater.Domain;

/// <summary>
/// Looks for a cheap plan in two phases. The first anneals several plans separately. The second joins
/// the early part of one good plan to the late part of another and anneals the result briefly.
/// </summary>
internal sealed class PlanSearch
{
    // The most work, two phases of this size, takes about four seconds in a Debug build. That leaves room for a slower machine.
    private const long MostPhaseWork = 25_000_000;
    private const long PhaseWorkPerShip = 1_400_000;
    private const int PlanCount = 8;
    private const int JoinCount = 100;
    private const double Hot = 6000;
    private const double Warm = 1000;
    private const double Cold = 200;
    private const int Seed = 1;
    private readonly Ship[] ships;
    private readonly long phaseWork;
    private readonly HarbourSchedule schedule;
    private readonly Annealer annealer;
    private readonly Random random = new(Seed);
    private readonly List<Plan> plans = [];

    public PlanSearch(Ship[] ships, int berthCount)
    {
        this.ships = ships;
        phaseWork = Math.Min(MostPhaseWork, ships.Length * PhaseWorkPerShip);
        schedule = new HarbourSchedule(ships, berthCount);
        annealer = new Annealer(ships, schedule, random);
    }

    public Plan Run()
    {
        FillGaps();
        for (var count = 0; count < PlanCount; count++)
        {
            Keep(annealer.Anneal(phaseWork / PlanCount, Hot, Cold));
        }

        for (var count = 0; count < JoinCount && Best.Cost > annealer.LowestCost; count++)
        {
            Join(plans[random.Next(plans.Count)], plans[random.Next(plans.Count)]);
            Keep(annealer.Anneal(phaseWork / JoinCount, Warm, Cold));
        }

        return Best;
    }

    private Plan Best => plans.MinBy(plan => plan.Cost)!;

    private void Keep(Plan plan)
    {
        if (plans.Exists(kept => kept.Cost == plan.Cost))
        {
            return;
        }

        plans.Add(plan);
        if (plans.Count > PlanCount)
        {
            plans.Remove(plans.MaxBy(kept => kept.Cost)!);
        }
    }

    private void Join(Plan early, Plan late)
    {
        for (var ship = 0; ship < ships.Length; ship++)
        {
            schedule.Remove(ship);
        }

        var cut = early.Berthings.Count > 0 ? early.Berthings[random.Next(early.Berthings.Count)].Arrival : long.MinValue;
        foreach (var berthing in early.Berthings.Where(berthing => berthing.Arrival < cut))
        {
            schedule.Place(berthing);
        }

        foreach (var berthing in late.Berthings)
        {
            if (schedule.Placed[berthing.Ship] is null && schedule.FindBlocker(berthing) is null)
            {
                schedule.Place(berthing);
            }
        }

        FillGaps();
    }

    private void FillGaps()
    {
        foreach (var ship in ships)
        {
            if (schedule.Placed[ship.Index] is null && schedule.FindFree(ship, long.MaxValue, random, 0) is { } berthing)
            {
                schedule.Place(berthing);
            }
        }
    }
}

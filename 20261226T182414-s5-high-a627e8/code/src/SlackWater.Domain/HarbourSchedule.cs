namespace SlackWater.Domain;

/// <summary>Where the waiting ships are at one moment of the search. The placed ships never break a rule against each other.</summary>
internal sealed class HarbourSchedule
{
    private const int PlacingWork = 2;
    private readonly Ship[] ships;
    private readonly ChannelTimetable channel;
    private readonly List<Berthing>[] berths;

    public HarbourSchedule(Ship[] ships, int berthCount)
    {
        this.ships = ships;
        channel = new ChannelTimetable(2 * ships.Length);
        berths = [.. Enumerable.Range(0, berthCount).Select(_ => new List<Berthing>(ships.Length))];
        Placed = new Berthing?[ships.Length];
        Cost = ships.Sum(ship => ship.LeftOutCost);
    }

    public Berthing?[] Placed { get; }

    public long Cost { get; private set; }

    /// <summary>
    /// Steps taken so far, each about as long as examining one arrival. The search stops at a number
    /// of steps because it may not read a clock.
    /// </summary>
    public long Work { get; set; }

    public void Place(Berthing berthing)
    {
        Work += PlacingWork;
        channel.Add(berthing.InboundFrom, berthing.Arrival, berthing.Ship);
        channel.Add(berthing.Departure, berthing.OutboundTo, berthing.Ship);
        var stays = berths[berthing.Berth];
        var index = stays.Count;
        while (index > 0 && stays[index - 1].Arrival > berthing.Arrival)
        {
            index--;
        }

        stays.Insert(index, berthing);
        Placed[berthing.Ship] = berthing;
        Cost += berthing.Cost - ships[berthing.Ship].LeftOutCost;
    }

    public void Remove(int ship)
    {
        if (Placed[ship] is not { } berthing)
        {
            return;
        }

        Work += PlacingWork;
        channel.Remove(berthing.InboundFrom, ship);
        channel.Remove(berthing.Departure, ship);
        berths[berthing.Berth].Remove(berthing);
        Placed[ship] = null;
        Cost -= berthing.Cost - ships[ship].LeftOutCost;
    }

    /// <summary>A placed ship that stands in the way of the berthing, or null when the berthing is free.</summary>
    public Berthing? FindBlocker(Berthing berthing)
    {
        Work++;
        var inbound = channel.FirstEndingAfter(berthing.InboundFrom);
        if (inbound < channel.Count && channel.From[inbound] < berthing.Arrival)
        {
            return Placed[channel.Ships[inbound]];
        }

        var outbound = channel.FirstEndingAfter(berthing.Departure);
        return outbound < channel.Count && channel.From[outbound] < berthing.OutboundTo
            ? Placed[channel.Ships[outbound]]
            : FindBerthBlocker(berthing);
    }

    /// <summary>The first free berthing up to a cost, passing over each one found with the given chance.</summary>
    public Berthing? FindFree(Ship ship, long highestCost, Random random, double skipChance)
    {
        var inbound = 0;
        var outbound = 0;
        var index = 0;
        while (index < ship.Choices.Length)
        {
            Work++;
            var choice = ship.Choices[index];
            var first = choice[0];
            if (first.Cost > highestCost)
            {
                return null;
            }

            var free = long.MaxValue;
            inbound = index == 0 ? channel.FirstEndingAfter(first.InboundFrom) : channel.FirstEndingAfter(first.InboundFrom, inbound);
            outbound = channel.FirstEndingAfter(first.Departure, Math.Max(inbound, outbound));
            if (inbound < channel.Count && channel.From[inbound] < first.Arrival)
            {
                free = channel.To[inbound] + ship.ShortestTransit;
            }
            else if (outbound < channel.Count && channel.From[outbound] < first.OutboundTo)
            {
                free = channel.To[outbound] - (first.Departure - first.Arrival);
            }
            else
            {
                foreach (var berthing in choice)
                {
                    var blocker = FindBerthBlocker(berthing);
                    if (blocker is null && random.NextDouble() >= skipChance)
                    {
                        return berthing;
                    }

                    free = Math.Min(free, blocker is null ? berthing.Arrival : blocker.Departure + ship.ShortestTurnaround);
                }
            }

            index = Math.Max(index + 1, ship.FirstChoiceFrom(free));
        }

        return null;
    }

    private Berthing? FindBerthBlocker(Berthing berthing)
    {
        var stays = berths[berthing.Berth];
        for (var index = 0; index < stays.Count; index++)
        {
            var other = stays[index];
            var turnaround = Math.Max(other.Turnaround, berthing.Turnaround);
            if (other.Departure + turnaround > berthing.Arrival)
            {
                return other.Arrival - turnaround < berthing.Departure ? other : null;
            }
        }

        return null;
    }
}

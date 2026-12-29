namespace SlackWater.Domain;

/// <summary>Which of the options are placed, where, and what the whole costs.</summary>
internal sealed class DaySchedule
{
    public const int Unplaced = -1;

    /// <summary>A placed stay as its berth sees it.</summary>
    private readonly record struct Booking(int Index, int From, int To, int Turnaround);

    private readonly DayOption[] _options;
    private readonly List<Booking>[] _berths;
    private readonly ChannelBook _channel;

    public DaySchedule(DayOption[] options, int berthCount)
    {
        _options = options;
        _berths = [.. Enumerable.Range(0, berthCount).Select(_ => new List<Booking>())];
        var horizon = options.Max(option =>
            option.Start + (ArrivalSteps.Last * ArrivalSteps.Minutes) + option.Blur + option.Stay + option.Transit.Max());
        _channel = new ChannelBook(horizon);
        Step = new int[options.Length];
        Berth = new int[options.Length];
        Array.Fill(Step, Unplaced);
        Cost = options.Sum(option => (long)LeftOutCost(option));
    }

    public int[] Step { get; }

    public int[] Berth { get; }

    public long Cost { get; private set; }

    /// <summary>How many arrivals have been tried: the clock of the search, the same on every machine.</summary>
    public long Work { get; private set; }

    public int Arrival(int index) => _options[index].Start + (Step[index] * ArrivalSteps.Minutes);

    public void Place(int index, int berth, int step)
    {
        Step[index] = step;
        Berth[index] = berth;
        var option = _options[index];
        var list = _berths[berth];
        var arrival = Arrival(index);
        var position = 0;
        while (position < list.Count && list[position].From < arrival)
        {
            position++;
        }

        list.Insert(position, new Booking(index, arrival, arrival + option.Blur + option.Stay, option.Turnaround[step]));
        BookTransits(index, taken: true);
        Cost += PlacedCost(_options[index], step) - LeftOutCost(_options[index]);
    }

    public void Remove(int index)
    {
        BookTransits(index, taken: false);
        var list = _berths[Berth[index]];
        list.RemoveAt(list.FindIndex(booking => booking.Index == index));
        Cost -= PlacedCost(_options[index], Step[index]) - LeftOutCost(_options[index]);
        Step[index] = Unplaced;
    }

    /// <summary>The first step below the limit that fits the berth beside the placed calls, or -1.</summary>
    public int Earliest(int index, int berth, int limit, int from = 0)
    {
        var option = _options[index];
        var steps = option.Steps[berth];
        if (steps is null)
        {
            return -1;
        }

        for (var step = steps.Next(from); step >= 0 && step < limit;)
        {
            Work++;
            var arrival = option.Start + (step * ArrivalSteps.Minutes);
            var free = FreeFrom(option, berth, step, arrival);
            if (free == arrival)
            {
                return step;
            }

            step = steps.Next((free - option.Start + ArrivalSteps.Minutes - 1) / ArrivalSteps.Minutes);
        }

        return -1;
    }

    private static int PlacedCost(DayOption option, int step) => option.Call.Priority * step * ArrivalSteps.Minutes;

    private static int LeftOutCost(DayOption option) => option.Call.Priority * DayCost.LeftOutMinutes;

    // The arrival itself when nothing is in the way, otherwise a later one worth trying.
    private int FreeFrom(DayOption option, int berth, int step, int arrival)
    {
        var free = arrival;
        var length = option.Blur + option.Stay;
        var turnaround = option.Turnaround[step];
        foreach (var other in _berths[berth])
        {
            var gap = Math.Max(turnaround, other.Turnaround);
            if (free < other.To + gap && other.From < free + length + gap)
            {
                free = other.To + gap;
            }
        }

        var transit = option.Transit[step];
        var taken = _channel.LastTaken(free - transit, free + option.Blur);
        if (taken >= 0)
        {
            free = taken + 1 + transit;
        }

        taken = _channel.LastTaken(free + option.Stay, free + length + transit);
        return taken >= 0 ? taken + 1 - option.Stay : free;
    }

    private void BookTransits(int index, bool taken)
    {
        var option = _options[index];
        var arrival = Arrival(index);
        var transit = option.Transit[Step[index]];
        _channel.Book(arrival - transit, arrival + option.Blur, taken);
        _channel.Book(arrival + option.Stay, arrival + option.Blur + option.Stay + transit, taken);
    }
}

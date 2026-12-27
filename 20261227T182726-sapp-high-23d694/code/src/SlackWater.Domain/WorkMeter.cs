namespace SlackWater.Domain;

/// <summary>Counts the effort of a search. Unlike a clock it gives the same count on every machine.</summary>
internal sealed class WorkMeter
{
    public long Done { get; private set; }

    public void Add(int amount) => Done += amount;
}

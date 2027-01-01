namespace SlackWater.Domain.DayPlanning;

internal sealed class Placement(Option option, int berth)
{
    public readonly Option Option = option;
    public readonly int Berth = berth;
}

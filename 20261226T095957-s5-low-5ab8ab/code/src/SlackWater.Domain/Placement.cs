namespace SlackWater.Domain;

/// <summary>Where a call is placed: an index into its options and an index into the harbour's berths.</summary>
internal readonly record struct Placement(int Option, int Berth)
{
    public const int LeftOutOption = -1;

    public static readonly Placement LeftOut = new(LeftOutOption, 0);

    public bool IsLeftOut => Option == LeftOutOption;
}

namespace SlackWater.Domain;

/// <summary>A slot of a waiting call. <paramref name="Group"/> and <paramref name="Berth"/> are positions in its slot groups.</summary>
internal readonly record struct Placement(int Step, int Group, int Berth)
{
    public static readonly Placement None = new(-1, 0, 0);

    public bool Exists => Step >= 0;
}

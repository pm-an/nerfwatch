using System.Text.Json;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Seed;

/// <summary>The harbour as it is before anybody uses it.</summary>
internal sealed record HarbourSeed(IReadOnlyList<Berth> Berths, IReadOnlyList<HarbourRules> Rules, IReadOnlyList<TidePoint> Tides)
{
    private const string ResourceName = "harbour.json";

    public static async Task<HarbourSeed> ReadAsync(CancellationToken cancellationToken)
    {
        await using var file = typeof(HarbourSeed).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The assembly has no resource {ResourceName}.");
        return await JsonSerializer.DeserializeAsync<HarbourSeed>(file, JsonSerializerOptions.Web, cancellationToken)
            ?? throw new InvalidOperationException($"The resource {ResourceName} is empty.");
    }
}

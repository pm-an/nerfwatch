using System.Text.Json;

namespace SlackWater.Infrastructure.Persistence;

internal static class SnakeCase
{
    public static string From(string name) => JsonNamingPolicy.SnakeCaseLower.ConvertName(name);
}

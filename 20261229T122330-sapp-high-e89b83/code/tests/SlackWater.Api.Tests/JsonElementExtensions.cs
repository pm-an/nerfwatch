using System.Text.Json;

namespace SlackWater.Api.Tests;

internal static class JsonElementExtensions
{
    public static string Id(this JsonElement element) => element.Text("id")!;

    public static string? Text(this JsonElement element, string property) => element.GetProperty(property).GetString();

    public static int Number(this JsonElement element, string property) => element.GetProperty(property).GetInt32();

    public static IReadOnlyList<string?> Texts(this JsonElement element, string list, string property) =>
        [.. element.GetProperty(list).EnumerateArray().Select(item => item.Text(property))];

    public static IReadOnlyList<string?> Texts(this JsonElement element, string list) =>
        [.. element.GetProperty(list).EnumerateArray().Select(item => item.GetString())];
}

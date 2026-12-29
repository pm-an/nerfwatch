using System.Text.Json;

namespace SlackWater.Api.Tests;

internal static class JsonShortcuts
{
    public static string? Text(this JsonElement element, string name) => element.GetProperty(name).GetString();

    public static string Id(this JsonElement element) => element.GetProperty("id").GetString()!;

    public static int Revision(this JsonElement element) => element.GetProperty("revision").GetInt32();

    public static List<string?> Texts(this JsonElement list) => [.. list.EnumerateArray().Select(item => item.GetString())];

    /// <summary>The texts of a list with a space between them, so that a test can compare them with one text.</summary>
    public static string Joined(this JsonElement list) => string.Join(' ', list.Texts());

    public static string Joined(this JsonElement list, string name) => string.Join(' ', list.Texts(name));

    public static List<string?> Texts(this JsonElement list, string name) => [.. list.EnumerateArray().Select(item => item.Text(name))];
}

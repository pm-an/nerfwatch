using System.Net;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

internal static class JsonExtensions
{
    public static async Task<JsonObject> ReadAsync(this HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(expected), body);
        return JsonNode.Parse(body)!.AsObject();
    }

    public static async Task<JsonObject> ReadProblemAsync(this HttpResponseMessage response, HttpStatusCode expected)
    {
        var problem = await response.ReadAsync(expected);
        Assert.Multiple(() =>
        {
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
            Assert.That(problem.Number("status"), Is.EqualTo((int)expected));
            Assert.That(problem.Text("title"), Is.Not.Empty);
        });
        return problem;
    }

    public static string Text(this JsonObject node, string field) => node[field]!.GetValue<string>();

    public static int Number(this JsonObject node, string field) => node[field]!.GetValue<int>();

    public static IReadOnlyList<JsonObject> Items(this JsonObject node, string field) =>
        [.. node[field]!.AsArray().Select(item => item!.AsObject())];

    public static IReadOnlyList<string> Texts(this JsonObject node, string field) =>
        [.. node[field]!.AsArray().Select(item => item!.GetValue<string>())];
}

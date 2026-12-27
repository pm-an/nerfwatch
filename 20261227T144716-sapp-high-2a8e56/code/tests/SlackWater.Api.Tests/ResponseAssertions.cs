using System.Text.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

internal static class ResponseAssertions
{
    /// <summary>The body of a response with the expected status. Every error must be a problem document.</summary>
    public static async Task<JsonElement> ReadAsync(this HttpResponseMessage response, int status)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.That((int)response.StatusCode, Is.EqualTo(status), text);
        if (status >= 400)
        {
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        }

        var body = JsonDocument.Parse(text).RootElement;
        if (status >= 400)
        {
            Assert.That(body.GetProperty("status").GetInt32(), Is.EqualTo(status));
        }

        return body;
    }

    public static string Id(this JsonElement element) => element.Text("id");

    public static string Text(this JsonElement element, string property) => element.GetProperty(property).GetString()!;

    public static string[] Texts(this JsonElement list) => [.. list.EnumerateArray().Select(item => item.GetString()!)];

    public static string[] Texts(this JsonElement list, string property) => [.. list.EnumerateArray().Select(item => item.Text(property))];
}

using System.Net;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class ErrorTests : ApiTest
{
    [TestCase("GET", "/nowhere", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/not-a-guid/history", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/7d6f0a57-4f53-4cf3-9d45-2cc0c1d7a111/history", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/7d6f0a57-4f53-4cf3-9d45-2cc0c1d7a111/suggestion", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/board", HttpStatusCode.MethodNotAllowed)]
    [TestCase("POST", "/api/calls", HttpStatusCode.UnsupportedMediaType)]
    public async Task AnswersWithAProblemDocument(string method, string path, HttpStatusCode status)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Add("Accept", "text/html");

        await ProblemAsync(await Client.SendAsync(request), status);
    }

    [Test]
    public async Task IsHealthyWhenTheDatabaseAnswers()
    {
        var response = await Client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}

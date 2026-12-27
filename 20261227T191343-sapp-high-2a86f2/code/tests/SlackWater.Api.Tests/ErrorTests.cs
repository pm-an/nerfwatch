using System.Net;
using System.Text;

namespace SlackWater.Api.Tests;

public sealed class ErrorTests : ApiTest
{
    [TestCase("GET", "/nowhere", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/42/history", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/calls", HttpStatusCode.MethodNotAllowed)]
    [TestCase("GET", "/api/closures", HttpStatusCode.MethodNotAllowed)]
    public async Task Answers_a_wrong_address_or_method_with_a_problem(string method, string address, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), address);
        request.Headers.Add("Accept", "text/html");
        await ReadProblemAsync(await Client.SendAsync(request), expected);
    }

    [TestCase("not json", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("null", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("[]", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("""{"from":"2027-03-01T08:00:00Z","to":"2027-03-01T09:00:00Z","reason":"\ud800"}""", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("from=now", "application/x-www-form-urlencoded", HttpStatusCode.UnsupportedMediaType)]
    public async Task Answers_a_body_it_cannot_read_with_a_problem(string body, string mediaType, HttpStatusCode expected)
    {
        using var content = new StringContent(body, Encoding.UTF8, mediaType);
        await ReadProblemAsync(await Client.PostAsync("/api/closures", content), expected);
    }

    [Test]
    public async Task Is_healthy_while_the_database_answers()
    {
        var answer = await Client.GetAsync("/health");
        Assert.That(answer.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}

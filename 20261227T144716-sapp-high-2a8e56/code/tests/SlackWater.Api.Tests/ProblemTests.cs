using System.Net.Http.Headers;
using System.Text;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class ProblemTests : ApiFixture
{
    private const string GoodCall =
        """{"vesselName":"Aurora","length":80,"draught":3,"needsShorePower":false,"requestedArrival":"2027-03-01T08:00:00Z","stayMinutes":180}""";

    private const string LongestTime = "9999-12-31T23:59:59.9999999Z";

    [TestCase("\"Aurora\"", "\"\"")]
    [TestCase("\"Aurora\"", "null")]
    [TestCase("\"Aurora\"", "\"Au\\u0000ra\"")]
    [TestCase("\"Aurora\"", "\"Au\\ud800ra\"")]
    [TestCase("\"length\":80", "\"length\":0")]
    [TestCase("\"length\":80", "\"length\":1e999")]
    [TestCase("\"length\":80", "\"length\":\"80\"")]
    [TestCase("\"draught\":3", "\"draught\":-1")]
    [TestCase("\"needsShorePower\":false,", "")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":29")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":20161")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":180.5")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":180,\"priority\":0")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":180,\"priority\":6")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":180,\"priority\":null")]
    [TestCase("2027-03-01T08:00:00Z", "yesterday")]
    [TestCase("2027-03-01T08:00:00Z", "2027-02-30T08:00:00Z")]
    [TestCase("2027-03-01T08:00:00Z", "0001-01-01T00:00:00+14:00")]
    [TestCase("{", "[")]
    public async Task An_invalid_call_is_refused(string part, string replacement)
    {
        await (await SendAsync(HttpMethod.Post, "/api/calls", GoodCall.Replace(part, replacement, StringComparison.Ordinal))).ReadAsync(400);

        Assert.That(await Api.CountAsync("calls"), Is.Zero);
    }

    [TestCase(100, 201)]
    [TestCase(101, 400)]
    public async Task A_vessel_name_has_at_most_100_characters(int length, int status) =>
        await (await SendAsync(HttpMethod.Post, "/api/calls", GoodCall.Replace("Aurora", new string('é', length), StringComparison.Ordinal)))
            .ReadAsync(status);

    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T08:00:00Z", "Dredging")]
    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T09:00:00Z", "")]
    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T09:00:00Z", "a\0b")]
    public async Task An_invalid_closure_is_refused(string from, string to, string reason) =>
        await (await Api.CloseAsync(from, to, reason)).ReadAsync(400);

    [TestCase("")]
    [TestCase("?from=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-02T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-01T00:00:01Z")]
    [TestCase("?from=x&to=y")]
    public async Task An_invalid_period_is_refused(string query) =>
        await (await SendAsync(HttpMethod.Get, "/api/board" + query)).ReadAsync(400);

    [TestCase("GET", "/api/nothing", 404)]
    [TestCase("GET", "/", 404)]
    [TestCase("GET", "/api/calls/no-id/suggestion", 404)]
    [TestCase("GET", "/api/calls/00000000-0000-0000-0000-000000000001/suggestion", 404)]
    [TestCase("GET", "/api/calls/00000000-0000-0000-0000-000000000001/history", 404)]
    [TestCase("DELETE", "/api/calls", 405)]
    [TestCase("POST", "/api/calls", 415, "text/plain")]
    [TestCase("POST", "/api/calls", 400)]
    [TestCase("PUT", "/api/day-plan", 400)]
    public async Task Every_error_is_a_problem_document(string method, string path, int status, string contentType = "application/json")
    {
        var body = method is "POST" or "PUT" ? """{ "stays": [null] """ + (path.EndsWith("plan", StringComparison.Ordinal) ? "}" : "") : null;

        await (await SendAsync(new HttpMethod(method), path, body, contentType, accept: "text/html")).ReadAsync(status);
    }

    [Test]
    public async Task Calls_and_closures_at_the_ends_of_the_calendar_do_not_stop_the_others()
    {
        await (await Api.CloseAsync("0001-01-01T00:00:00Z", "0001-01-02T00:00:00Z")).ReadAsync(201);
        await (await Api.CloseAsync("9999-12-31T00:00:00Z", LongestTime)).ReadAsync(201);
        var first = await Api.CreateCallAsync("First", "0001-01-01T00:00:00Z", stay: 20160);
        var last = await Api.CreateCallAsync("Last", LongestTime, stay: 20160, draught: 1e28, length: 1e28);
        var normal = await Api.CreateCallAsync();

        foreach (var call in new[] { first, last })
        {
            await Api.GetAsync($"/api/calls/{call.Id()}/suggestion");
            await (await Api.PlanAsync(call, "A", call.Text("requestedArrival"))).ReadAsync(422);
        }

        var board = await Api.GetBoardAsync();
        var proposal = await Api.GetAsync("/api/day-plan");
        Assert.That(board.GetProperty("calls").GetArrayLength(), Is.EqualTo(3));
        Assert.That(proposal.GetProperty("stays").Texts("callId"), Is.EqualTo(new[] { normal.Id() }));
        await Api.GetBoardAsync("0001-01-01T00:00:00Z", "0001-01-20T00:00:00Z");
        await Api.GetBoardAsync("9999-12-20T00:00:00Z", LongestTime);
    }

    [Test]
    public async Task Health_answers_while_the_database_does() =>
        Assert.That((int)(await SendAsync(HttpMethod.Get, "/health")).StatusCode, Is.EqualTo(200));

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string path, string? body = null, string contentType = "application/json", string accept = "*/*")
    {
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        request.Headers.Accept.Add(MediaTypeWithQualityHeaderValue.Parse(accept));
        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, contentType);
        }

        return await Api.Client.SendAsync(request);
    }
}

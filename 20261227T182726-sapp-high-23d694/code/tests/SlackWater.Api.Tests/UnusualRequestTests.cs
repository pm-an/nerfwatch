using System.Text;

namespace SlackWater.Api.Tests;

public sealed class UnusualRequestTests : HarbourFixture
{
    [TestCase("GET", "/nowhere", null, "application/json", 404)]
    [TestCase("DELETE", "/api/board", null, "application/json", 405)]
    [TestCase("POST", "/api/calls", "{ not json", "application/json", 400)]
    [TestCase("POST", "/api/calls", "null", "application/json", 400)]
    [TestCase("POST", "/api/calls", "[]", "application/json", 400)]
    [TestCase("POST", "/api/calls", "", "application/json", 400)]
    [TestCase("POST", "/api/calls", "vesselName=Aurora", "application/x-www-form-urlencoded", 415)]
    [TestCase("GET", "/api/calls/not-a-guid/suggestion", null, "application/json", 400)]
    [TestCase("GET", "/api/calls/5b2f7c1e-0000-0000-0000-000000000000/suggestion", null, "application/json", 404)]
    [TestCase("GET", "/api/calls/5b2f7c1e-0000-0000-0000-000000000000/history", null, "application/json", 404)]
    [TestCase("PUT", "/api/calls/5b2f7c1e-0000-0000-0000-000000000000/plan", """{"berth":"\u0000","arrival":"2027-03-01T10:00:00Z","expectedRevision":1}""", "application/json", 400)]
    public async Task Every_failure_is_a_problem_document(string method, string path, string? body, string contentType, int expected)
    {
        foreach (var accept in new[] { "*/*", "application/json", "text/html", "text/plain", "application/xml" })
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), path);
            request.Content = body is null ? null : new StringContent(body, Encoding.UTF8, contentType);
            request.Headers.Add("Accept", accept);

            using var response = await Client.SendAsync(request);

            Assert.That(
                ((int)response.StatusCode, response.Content.Headers.ContentType?.MediaType),
                Is.EqualTo((expected, "application/problem+json")),
                accept);
        }
    }

    [Test]
    public async Task A_body_in_another_encoding_than_it_says_is_refused()
    {
        using var content = new ByteArrayContent(Encoding.UTF8.GetBytes("""{"a":1}"""));
        content.Headers.Add("Content-Type", "application/json; charset=utf-16");

        using var response = await Client.PostAsync(new Uri("/api/calls", UriKind.Relative), content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Calls_and_closures_at_the_edges_do_not_stop_the_others()
    {
        string[] edges = ["0001-01-01T00:00:00Z", "9999-12-31T23:59:59.9999999Z"];
        foreach (var edge in edges)
        {
            var id = await CreateCallAsync(NewCall("Edge", edge, 20160));
            Assert.That((await GetAsync($"/api/calls/{id}/suggestion"))["slot"], Is.Null);
            await SendForAsync(HttpStatusCode.UnprocessableEntity, HttpMethod.Put, $"/api/calls/{id}/plan", NewPlan("C", edge));
        }

        var huge = NewCall("Huge");
        huge["length"] = decimal.MaxValue;
        huge["draught"] = decimal.MaxValue;
        await CreateCallAsync(huge);
        var ordinary = await CreateCallAsync(NewCall("Ordinary"));

        var proposal = await GetAsync("/api/day-plan");
        await PlanAsync(ordinary, "A", "2027-03-01T10:00:00Z");
        await CloseAsync(edges[0], edges[1], "For ever");

        Assert.That(Texts(proposal["stays"]!, "callId"), Is.EqualTo(new[] { ordinary }));
        Assert.That(await HistoryAsync(ordinary), Is.EqualTo(new[] { "ClosureAffected", "Planned", "Created" }));
        Assert.That((await GetAsync("/api/board?from=2027-03-01T00:00:00Z"))["calls"]!.AsArray(), Has.Count.EqualTo(4));
        await GetAsync("/api/board?from=0001-01-01T00:00:00Z");
        await GetAsync("/api/board?to=9999-12-31T23:59:59Z");
        await SendForAsync(HttpStatusCode.BadRequest, HttpMethod.Get, "/api/board?to=0001-01-01T00:00:00Z");
    }

    [Test]
    public async Task Times_may_have_any_offset_and_none_means_utc()
    {
        var call = await SendForAsync(HttpStatusCode.Created, HttpMethod.Post, "/api/calls", NewCall(requestedArrival: "2027-03-01T10:00:00.5"));
        await CloseAsync("2027-03-01T10:00:00Z", "2027-03-01T12:00:00Z");

        var board = await GetAsync("/api/board?from=2027-03-01T13:30:00%2B02:00&to=2027-03-01T23:00:00");

        Assert.That(Text(call, "requestedArrival"), Is.EqualTo("2027-03-01T10:00:00.5Z"));
        Assert.That(board["closures"]!.AsArray(), Has.Count.EqualTo(1));
    }
}

using System.Net;
using System.Net.Http.Headers;
using System.Text;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class InputTests : ApiTest
{
    private const string Valid =
        """{"vesselName":"Tern","length":80,"draught":4,"needsShorePower":false,"requestedArrival":"2027-03-01T08:00:00Z","stayMinutes":60}""";

    [TestCase("\"Tern\"", "\"\"")]
    [TestCase("\"Tern\"", "null")]
    [TestCase("\"Tern\"", "\"a\\u0000b\"")]
    [TestCase("\"Tern\"", "\"\\ud800\"")]
    [TestCase("\"length\":80", "\"length\":0")]
    [TestCase("\"length\":80", "\"length\":\"80\"")]
    [TestCase("\"length\":80", "\"length\":1e400")]
    [TestCase("\"draught\":4,", "")]
    [TestCase("\"stayMinutes\":60", "\"stayMinutes\":29")]
    [TestCase("\"stayMinutes\":60", "\"stayMinutes\":20161")]
    [TestCase("\"stayMinutes\":60", "\"stayMinutes\":60,\"priority\":6")]
    [TestCase("2027-03-01T08:00:00Z", "tomorrow")]
    [TestCase("2027-03-01T08:00:00Z", "0001-01-01T00:00:00+05:00")]
    public async Task A_call_with_bad_input_is_refused(string part, string replacement)
    {
        await ReadAsync(await SendAsync(Valid.Replace(part, replacement, StringComparison.Ordinal)), HttpStatusCode.BadRequest);

        Assert.That(await CountAsync("ship_calls"), Is.Zero);
    }

    [TestCase("")]
    [TestCase("null")]
    [TestCase("[]")]
    [TestCase("{not json")]
    public async Task A_body_that_is_not_a_call_is_refused(string body) =>
        await ReadAsync(await SendAsync(body), HttpStatusCode.BadRequest);

    [Test]
    public async Task A_body_of_another_type_is_refused() =>
        await ReadAsync(await SendAsync(Valid, "text/plain"), HttpStatusCode.UnsupportedMediaType);

    [TestCase("GET", "/api/nothing", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/not-an-id/history", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/board", HttpStatusCode.MethodNotAllowed)]
    public async Task Errors_are_problem_documents_whatever_the_client_accepts(string method, string url, HttpStatusCode status)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));

        await ReadAsync(await Client.SendAsync(request), status);
    }

    [Test]
    public async Task Unknown_ids_are_not_found()
    {
        var id = Guid.NewGuid();

        await GetAsync($"/api/calls/{id}/suggestion", HttpStatusCode.NotFound);
        await GetAsync($"/api/calls/{id}/history", HttpStatusCode.NotFound);
        await PostAsync($"/api/calls/{id}/cancel", new { expectedRevision = 1 }, HttpStatusCode.NotFound);
    }

    [Test]
    public async Task The_extremes_of_input_do_not_stop_the_other_ships()
    {
        await CreateCallAsync("0001-01-01T00:00:00Z", 20160, length: 1e27, draught: 1e27, vessel: "Old");
        var last = await CreateCallAsync("9999-12-31T23:59:59Z", 20160, vessel: "Late");
        var usual = await CreateCallAsync();
        await PostAsync(
            "/api/closures",
            new { from = "9999-01-01T00:00:00Z", to = "9999-12-31T23:59:59.999Z", reason = "Far off" },
            HttpStatusCode.Created);

        var plan = await GetAsync("/api/day-plan");
        var board = await GetAsync("/api/board?from=9999-12-01T00:00:00Z&to=9999-12-31T23:00:00Z");
        var early = await GetAsync("/api/board?from=0001-01-01T00:00:00Z&to=0001-01-02T00:00:00Z");
        await GetAsync($"/api/calls/{Id(last)}/suggestion");
        await PlanAsync(last, "A", "9999-12-31T23:00:00Z", expected: HttpStatusCode.UnprocessableEntity);

        Assert.That(Texts(plan.GetProperty("stays"), "callId"), Is.EqualTo(new[] { Id(usual) }));
        Assert.That(plan.GetProperty("leftOut").GetArrayLength(), Is.EqualTo(2));
        Assert.That(board.GetProperty("calls").GetArrayLength(), Is.EqualTo(3));
        Assert.That(early.GetProperty("calls").GetArrayLength(), Is.EqualTo(3));
    }

    private async Task<HttpResponseMessage> SendAsync(string body, string type = "application/json")
    {
        using var content = new StringContent(body, Encoding.UTF8, type);
        return await Client.PostAsync(new Uri("/api/calls", UriKind.Relative), content);
    }
}

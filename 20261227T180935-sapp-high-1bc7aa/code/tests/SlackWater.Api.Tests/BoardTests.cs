using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class BoardTests : ApiTest
{
    [Test]
    public async Task Board_shows_the_seed()
    {
        var board = await ReadAsync("2027-03-01T00:20:00Z", "2027-03-02T00:00:00Z");

        Assert.That(
            board["berths"]!.ToJsonString(),
            Is.EqualTo("""[{"code":"A","length":120.0,"depth":6.5,"hasShorePower":true},{"code":"B","length":90.0,"depth":5.0,"hasShorePower":false},{"code":"C","length":180.0,"depth":9.0,"hasShorePower":true}]"""));
        Assert.That(
            board["rules"]!.ToJsonString(),
            Is.EqualTo("""[{"validFrom":"2027-01-01T00:00:00Z","channelDepth":5.0,"underKeelClearance":1.0,"berthClearance":0.3,"turnaroundMinutes":30,"transitMinutes":60}]"""));
    }

    [Test]
    public async Task Tides_reach_one_point_past_each_side_of_the_period()
    {
        var board = await ReadAsync("2027-03-01T12:00:00Z", "2027-03-01T20:00:00Z");
        Assert.That(
            board["tides"]!.AsArray().Select(point => (string?)point!["at"]),
            Is.EqualTo(Texts("2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z", "2027-03-01T18:55:00Z", "2027-03-02T01:05:00Z")));
    }

    [Test]
    public async Task Calls_without_a_plan_always_show_and_planned_ones_only_near_the_period()
    {
        var waiting = await Api.CreateCallAsync("2029-01-01T00:00:00Z");
        var planned = await Api.CreatePlannedCallAsync("A", "2027-03-01T08:00:00Z");
        var cancelled = await Api.CreateCallAsync();
        await Api.Client.PostAsJsonAsync($"/api/calls/{cancelled["id"]}/cancel", new { expectedRevision = 1 });
        var (waitingId, plannedId) = ((string?)waiting["id"], (string?)planned["id"]);

        // The visit lasts from 07:00 to 11:00 with both transits.
        Assert.That(IdsIn(await ReadAsync("2027-03-01T10:59:00Z", "2027-03-02T00:00:00Z")), Is.EquivalentTo(new[] { waitingId, plannedId }));
        Assert.That(IdsIn(await ReadAsync("2027-03-01T11:00:00Z", "2027-03-02T00:00:00Z")), Is.EquivalentTo(new[] { waitingId }));
        Assert.That(IdsIn(await ReadAsync("2027-03-01T00:00:00Z", "2027-03-01T07:00:00Z")), Is.EquivalentTo(new[] { waitingId }));
        Assert.That(IdsIn(await ReadAsync("2027-03-01T09:00:00%2B02:00", "2027-03-01T09:01:00%2B02:00")), Is.EquivalentTo(new[] { waitingId, plannedId }));
    }

    [Test]
    public async Task Closures_show_when_they_overlap_the_period()
    {
        await Api.Client.PostAsJsonAsync("/api/closures", new { from = "2027-03-01T10:00:00Z", to = "2027-03-01T12:00:00Z", reason = "Regatta" });
        Assert.That((await ReadAsync("2027-03-01T11:59:00Z", "2027-03-02T00:00:00Z"))["closures"]!.AsArray(), Has.Count.EqualTo(1));
        Assert.That((await ReadAsync("2027-03-01T12:00:00Z", "2027-03-02T00:00:00Z"))["closures"]!.AsArray(), Is.Empty);
        Assert.That((await ReadAsync("2027-02-01T00:00:00Z", "2027-03-01T10:00:00Z"))["closures"]!.AsArray(), Is.Empty);
    }

    [TestCase("")]
    [TestCase("?from=2027-03-01T00:00:00Z")]
    [TestCase("?to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-01T00:01:00Z")]
    [TestCase("?from=yesterday&to=2027-04-01T00:00:00Z")]
    public async Task Period_must_be_complete_and_at_most_31_days(string period) =>
        await SlackWaterApi.ReadProblemAsync(await Api.Client.GetAsync($"/api/board{period}"), HttpStatusCode.BadRequest);

    [TestCase("0001-01-01T00:00:00Z", "0001-01-02T00:00:00Z")]
    [TestCase("9999-12-31T00:00:00Z", "9999-12-31T23:59:59.9999999Z")]
    [TestCase("2027-03-01T00:00:00Z", "2027-04-01T00:00:00Z")]
    public Task Any_period_within_the_limits_is_answered(string from, string to) => ReadAsync(from, to);

    private Task<JsonNode> ReadAsync(string from, string to) => Api.GetAsync($"/api/board?from={from}&to={to}");

    private static IEnumerable<string?> IdsIn(JsonNode board) => board["calls"]!.AsArray().Select(call => (string?)call!["id"]);
}

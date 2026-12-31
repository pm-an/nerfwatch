using System.Net;

namespace SlackWater.Api.Tests;

public sealed class BoardTests : ApiTest
{
    [Test]
    public async Task An_empty_database_gets_the_seed()
    {
        var board = await GetAsync("/api/board?from=2027-02-20T00:00:00Z&to=2027-03-10T00:00:00Z");

        Assert.Multiple(() =>
        {
            Assert.That(board["berths"]!.ToJsonString(), Is.EqualTo(
                """[{"code":"A","length":120.0,"depth":6.5,"hasShorePower":true},{"code":"B","length":90.0,"depth":5.0,"hasShorePower":false},{"code":"C","length":180.0,"depth":9.0,"hasShorePower":true}]"""));
            Assert.That(board["tides"]!.AsArray(), Has.Count.EqualTo(13));
            Assert.That(board["rules"]!.ToJsonString(), Is.EqualTo(
                """[{"validFrom":"2027-01-01T00:00:00Z","channelDepth":5.0,"underKeelClearance":1.0,"berthClearance":0.3,"turnaroundMinutes":30,"transitMinutes":60}]"""));
        });
    }

    [Test]
    public async Task Tides_are_those_in_the_period_and_one_on_each_side()
    {
        var board = await GetAsync("/api/board?from=2027-03-01T10:00:00%2B02:00&to=2027-03-01T13:00:00Z");

        Assert.That(
            board["tides"]!.AsArray().Select(tide => (string?)tide!["at"]),
            Is.EqualTo(List("2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z", "2027-03-01T18:55:00Z")));
    }

    // The visit takes from 15:45, when the inbound transit starts, to 20:45, when the outbound one ends.
    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T15:45:00Z", 0)]
    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T15:46:00Z", 1)]
    [TestCase("2027-03-01T20:44:00Z", "2027-03-02T10:00:00Z", 1)]
    [TestCase("2027-03-01T20:45:00Z", "2027-03-02T10:00:00Z", 0)]
    public async Task Planned_calls_show_when_their_visit_with_transits_overlaps(string from, string to, int expected)
    {
        await PlannedAsync(Ship(), "B", "2027-03-01T16:45:00Z");

        Assert.That((await GetAsync($"/api/board?from={from}&to={to}"))["calls"]!.AsArray(), Has.Count.EqualTo(expected));
    }

    [Test]
    public async Task Calls_without_a_plan_show_in_every_period_and_cancelled_ones_in_none()
    {
        await CreateAsync(Ship("Waiting"));
        await PlannedAsync(Ship("Hit"), "B", "2027-03-01T16:45:00Z");
        await CloseAsync("2027-03-01T16:00:00Z", "2027-03-01T17:00:00Z");
        await CancelAsync(await CreateAsync(Ship("Cancelled")));

        var board = await GetAsync("/api/board?from=2030-01-01T00:00:00Z&to=2030-01-02T00:00:00Z");

        Assert.That(board["calls"]!.AsArray().Select(call => (string?)call!["vesselName"]), Is.EquivalentTo(List("Waiting", "Hit")));
    }

    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T09:00:00Z", 1)]
    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T11:00:00Z", 0)]
    [TestCase("2027-03-01T07:00:00Z", "2027-03-01T08:00:00Z", 0)]
    public async Task Closures_show_when_they_overlap(string from, string to, int expected)
    {
        await ReadAsync(await CloseAsync("2027-03-01T08:00:00Z", "2027-03-01T10:00:00Z"), HttpStatusCode.Created);

        Assert.That((await GetAsync($"/api/board?from={from}&to={to}"))["closures"]!.AsArray(), Has.Count.EqualTo(expected));
    }

    [TestCase("")]
    [TestCase("?from=2027-03-01T00:00:00Z")]
    [TestCase("?from=yesterday&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-02T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-01T00:00:01Z")]
    [TestCase("?from=0001-01-01T00:00:00Z&to=9999-12-31T23:59:59Z")]
    public async Task A_wrong_period_is_refused(string query) =>
        await AssertProblemAsync(await Client.GetAsync($"/api/board{query}"), HttpStatusCode.BadRequest);

    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-01T00:00:00Z")]
    [TestCase("?from=0001-01-01T00:00:00Z&to=0001-01-02T00:00:00Z")]
    [TestCase("?from=9999-12-30T00:00:00Z&to=9999-12-31T23:59:59.9999999Z")]
    public async Task The_longest_and_the_most_distant_periods_are_answered(string query)
    {
        await PlannedAsync(Ship(), "B", "2027-03-01T16:45:00Z");

        await GetAsync($"/api/board{query}");
    }
}

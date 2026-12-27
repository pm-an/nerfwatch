using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

internal sealed class BoardTests : ApiTest
{
    private static readonly string[] BerthCodes = ["A", "B", "C"];

    private static readonly string[] TidesAroundTheMorning =
        ["2027-03-01T00:20:00Z", "2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z", "2027-03-01T18:55:00Z"];

    [Test]
    public async Task A_new_database_shows_the_seed()
    {
        var board = await BoardAsync("2027-03-01T00:00:00Z", "2027-03-05T00:00:00Z");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(board["berths"]!.AsArray().Select(berth => (string)berth!["code"]!), Is.EqualTo(BerthCodes));
            Assert.That(board["tides"]!.AsArray(), Has.Count.EqualTo(13));
            Assert.That((int)board["rules"]![0]!["transitMinutes"]!, Is.EqualTo(60));
            Assert.That((string)board["tides"]![1]!["at"]!, Is.EqualTo("2027-03-01T06:30:00Z"));
        }
    }

    [Test]
    public async Task Tides_reach_to_the_nearest_point_on_each_side()
    {
        var board = await BoardAsync("2027-03-01T07:00:00+01:00", "2027-03-01T13:00:00Z");

        Assert.That(
            board["tides"]!.AsArray().Select(point => (string)point!["at"]!),
            Is.EqualTo(TidesAroundTheMorning));
    }

    [TestCase("2027-03-01T11:59:00Z", "2027-03-01T13:00:00Z", 1, Description = "The last minute of the way out")]
    [TestCase("2027-03-01T12:00:00Z", "2027-03-01T13:00:00Z", 0, Description = "After the way out")]
    [TestCase("2027-03-01T06:00:00Z", "2027-03-01T07:01:00Z", 1, Description = "The first minute of the way in")]
    [TestCase("2027-03-01T06:00:00Z", "2027-03-01T07:00:00Z", 0, Description = "Before the way in")]
    public async Task A_planned_call_shows_when_its_visit_touches_the_period(string from, string to, int expected)
    {
        await PlannedAsync("A", Morning, NewCall());

        Assert.That((await BoardAsync(from, to))["calls"]!.AsArray(), Has.Count.EqualTo(expected));
    }

    [Test]
    public async Task Waiting_calls_show_in_every_period_and_cancelled_ones_in_none()
    {
        await CreateAsync(NewCall("Waits"));
        var cancelled = await CreateAsync(NewCall("Cancelled"));
        await ReadAsync(await Client.PostAsJsonAsync($"/api/calls/{cancelled["id"]}/cancel", new JsonObject { ["expectedRevision"] = 1 }));

        var calls = (await BoardAsync("2030-01-01T00:00:00Z", "2030-01-02T00:00:00Z"))["calls"]!.AsArray();

        Assert.That((string)calls.Single()!["vesselName"]!, Is.EqualTo("Waits"));
    }

    [TestCase("")]
    [TestCase("?from=2027-03-01T00:00:00Z")]
    [TestCase("?from=yesterday&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-02T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-01T00:00:01Z")]
    public async Task A_wrong_period_is_invalid(string query) =>
        await ReadAsync(await Client.GetAsync($"/api/board{query}"), HttpStatusCode.BadRequest);

    [Test]
    public async Task The_longest_period_is_31_days() =>
        await BoardAsync("2027-03-01T00:00:00Z", "2027-04-01T00:00:00Z");
}

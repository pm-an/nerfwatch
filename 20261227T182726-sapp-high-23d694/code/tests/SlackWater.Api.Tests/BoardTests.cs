using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class BoardTests : HarbourFixture
{
    [Test]
    public async Task The_board_shows_the_seeded_harbour()
    {
        var board = await GetAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z");

        Assert.That(board["berths"]!.ToJsonString(), Is.EqualTo(
            """[{"code":"A","length":120,"depth":6.5,"hasShorePower":true},{"code":"B","length":90,"depth":5.0,"hasShorePower":false},{"code":"C","length":180,"depth":9.0,"hasShorePower":true}]"""));
        Assert.That(board["rules"]!.ToJsonString(), Is.EqualTo(
            """[{"validFrom":"2027-01-01T00:00:00Z","channelDepth":5.0,"underKeelClearance":1.0,"berthClearance":0.3,"turnaroundMinutes":30,"transitMinutes":60}]"""));
    }

    [Test]
    public async Task Tides_reach_one_point_past_both_ends_of_the_period()
    {
        var board = await GetAsync("/api/board?from=2027-03-01T06:30:00Z&to=2027-03-01T18:55:00Z");

        Assert.That(
            Texts(board["tides"]!, "at"),
            Is.EqualTo(new[] { "2027-03-01T00:20:00Z", "2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z", "2027-03-01T18:55:00Z" }));
    }

    [TestCase("2027-03-01T14:00:00Z", "2027-03-01T15:00:00Z", false)]
    [TestCase("2027-03-01T13:59:00Z", "2027-03-01T15:00:00Z", true)]
    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T09:01:00Z", true)]
    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T09:00:00Z", false)]
    public async Task A_planned_call_is_in_view_while_it_moves_or_lies_in_the_harbour(string from, string to, bool inView)
    {
        await PlanAsync(await CreateCallAsync(NewCall("Planned")), "A", "2027-03-01T10:00:00Z");

        var board = await GetAsync($"/api/board?from={from}&to={to}");

        Assert.That(Texts(board["calls"]!, "vesselName"), Is.EqualTo(inView ? new[] { "Planned" } : []));
    }

    [Test]
    public async Task Open_calls_are_always_in_view_and_cancelled_ones_never()
    {
        await CreateCallAsync(NewCall("Waiting"));
        await PlanAsync(await CreateCallAsync(NewCall("Lost its plan")), "A", "2027-03-01T10:00:00Z");
        await CloseAsync("2027-03-01T09:00:00Z", "2027-03-01T09:30:00Z");
        var cancelled = await CreateCallAsync(NewCall("Cancelled"));
        await SendForAsync(HttpStatusCode.OK, HttpMethod.Post, $"/api/calls/{cancelled}/cancel", new JsonObject { ["expectedRevision"] = 1 });

        var board = await GetAsync("/api/board?from=2028-01-01T00:00:00Z&to=2028-01-03T00:00:00Z");

        Assert.That(Texts(board["calls"]!, "vesselName"), Is.EqualTo(new[] { "Waiting", "Lost its plan" }));
    }

    [TestCase("2027-03-01T12:00:00Z", "2027-03-02T00:00:00Z", false)]
    [TestCase("2027-03-01T11:59:00Z", "2027-03-02T00:00:00Z", true)]
    [TestCase("2027-03-01T00:00:00Z", "2027-03-01T10:00:00Z", false)]
    public async Task Closures_in_view_overlap_the_period(string from, string to, bool inView)
    {
        await CloseAsync("2027-03-01T10:00:00Z", "2027-03-01T12:00:00Z", "Regatta");

        var board = await GetAsync($"/api/board?from={from}&to={to}");

        Assert.That(Texts(board["closures"]!, "reason"), Is.EqualTo(inView ? new[] { "Regatta" } : []));
    }

    [Test]
    public async Task Without_a_period_the_board_starts_today_and_shows_two_days()
    {
        await CloseAsync("2027-02-26T00:00:00Z", "2027-02-27T00:00:00Z", "Yesterday");
        await CloseAsync("2027-02-28T23:00:00Z", "2027-03-02T00:00:00Z", "Tomorrow");
        await CloseAsync("2027-03-01T00:00:00Z", "2027-03-02T00:00:00Z", "Later");

        Assert.That(Texts((await GetAsync("/api/board"))["closures"]!, "reason"), Is.EqualTo(new[] { "Tomorrow" }));
    }

    [TestCase("from=2027-03-01T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("from=2027-03-02T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("from=2027-03-01T00:00:00Z&to=2027-04-01T00:00:01Z")]
    [TestCase("from=yesterday")]
    public async Task A_period_that_makes_no_sense_is_refused(string query) =>
        await SendForAsync(HttpStatusCode.BadRequest, HttpMethod.Get, $"/api/board?{query}");

    [Test]
    public async Task A_period_of_31_days_is_accepted() => await GetAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-04-01T00:00:00Z");
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SlackWater.Api.Tests;

public sealed class BoardTests : ApiTests
{
    [Test]
    public async Task The_seed_is_on_the_board()
    {
        var board = await GetBoardAsync("2027-03-01T00:00:00Z", "2027-03-03T00:00:00Z");

        Assert.That(Texts(board.GetProperty("berths"), "code"), Is.EqualTo("A, B, C"));
        Assert.That(board.GetProperty("berths")[1].GetRawText(), Is.EqualTo("""{"code":"B","length":90,"depth":5.0,"hasShorePower":false}"""));
        Assert.That(
            board.GetProperty("rules").GetRawText(),
            Is.EqualTo("""[{"validFrom":"2027-01-01T00:00:00Z","channelDepth":5.0,"underKeelClearance":1.0,"berthClearance":0.3,"turnaroundMinutes":30,"transitMinutes":60}]"""));
    }

    [TestCase("2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z", "2027-03-01T00:20:00Z", "2027-03-01T12:45:00Z")]
    [TestCase("2027-03-01T06:31:00Z", "2027-03-01T12:46:00Z", "2027-03-01T06:30:00Z", "2027-03-01T18:55:00Z")]
    [TestCase("2027-02-01T00:00:00Z", "2027-02-02T00:00:00Z", "2027-03-01T00:20:00Z", "2027-03-01T00:20:00Z")]
    public async Task Tide_points_reach_one_past_each_side_of_the_period(string from, string to, string first, string last)
    {
        var times = Texts((await GetBoardAsync(from, to)).GetProperty("tides"), "at");

        Assert.That(times, Does.StartWith(first));
        Assert.That(times, Does.EndWith(last));
    }

    [TestCase("2027-03-01T08:59:00Z", "2027-03-01T10:00:00Z", 1)]
    [TestCase("2027-03-01T09:00:00Z", "2027-03-01T10:00:00Z", 0)]
    [TestCase("2027-03-01T04:00:00Z", "2027-03-01T05:01:00Z", 1)]
    [TestCase("2027-03-01T04:00:00Z", "2027-03-01T05:00:00Z", 0)]
    public async Task A_planned_ship_is_on_the_board_while_its_visit_with_transits_overlaps_the_period(string from, string to, int count)
    {
        // At the berth from 06:00 to 08:00, so in the channel from 05:00 and until 09:00.
        await PlanAsync(await CreateSmallAsync("2027-03-01T06:00:00Z", stayMinutes: 120), "B", "2027-03-01T06:00:00Z");

        Assert.That((await GetBoardAsync(from, to)).GetProperty("calls").GetArrayLength(), Is.EqualTo(count));
    }

    [Test]
    public async Task Waiting_ships_are_always_on_the_board_and_cancelled_ones_never()
    {
        await CreateSmallAsync("2030-01-01T00:00:00Z", "Waiting");
        var cancelled = await CreateSmallAsync("2027-03-01T06:00:00Z", "Cancelled");
        await Client.PostAsJsonAsync($"/api/calls/{IdOf(cancelled)}/cancel", new { expectedRevision = 1 });

        var board = await GetBoardAsync("2027-03-01T00:00:00Z", "2027-03-03T00:00:00Z");

        Assert.That(Texts(board.GetProperty("calls"), "vesselName"), Is.EqualTo("Waiting"));
    }

    [Test]
    public async Task Closures_are_on_the_board_when_they_overlap_the_period()
    {
        await Client.PostAsJsonAsync("/api/closures", new { from = "2027-03-01T00:00:00Z", to = "2027-03-01T05:00:00Z", reason = "Dredging" });

        Assert.That(Texts((await GetBoardAsync("2027-03-01T04:59:00Z", "2027-03-01T10:00:00Z")).GetProperty("closures"), "reason"), Is.EqualTo("Dredging"));
        Assert.That(Texts((await GetBoardAsync("2027-03-01T05:00:00Z", "2027-03-01T10:00:00Z")).GetProperty("closures"), "reason"), Is.Empty);
    }

    [TestCase("")]
    [TestCase("?from=2027-03-01T00:00:00Z")]
    [TestCase("?from=yesterday&to=today")]
    [TestCase("?from=2027-03-02T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-01T00:00:01Z")]
    [TestCase("?from=0001-01-01T00:00:00Z&to=0001-01-02T00:00:00Z")]
    [TestCase("?from=9999-12-30T00:00:00Z&to=9999-12-31T23:59:59Z")]
    public async Task An_invalid_period_is_refused(string query) =>
        await ReadProblemAsync(await Client.GetAsync($"/api/board{query}"), HttpStatusCode.BadRequest);

    [Test]
    public async Task A_period_of_31_days_with_offsets_is_accepted() =>
        await GetBoardAsync("2027-03-01T02:00:00+02:00", "2027-03-31T19:00:00-05:00");

    private Task<JsonElement> GetBoardAsync(string from, string to) =>
        GetAsync($"/api/board?from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}");
}

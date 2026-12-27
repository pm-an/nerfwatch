using System.Net;

namespace SlackWater.Api.Tests;

public sealed class BoardTests : ApiTest
{
    [Test]
    public async Task An_empty_database_starts_with_the_seed()
    {
        var board = await GetBoardAsync("2027-03-01T00:00:00Z", "2027-03-05T00:00:00Z");

        Assert.Multiple(() =>
        {
            Assert.That(
                board["berths"]!.ToJsonString(),
                Is.EqualTo("""[{"code":"A","length":120,"depth":6.5,"hasShorePower":true},{"code":"B","length":90,"depth":5.0,"hasShorePower":false},{"code":"C","length":180,"depth":9.0,"hasShorePower":true}]"""));
            Assert.That(
                board["rules"]!.ToJsonString(),
                Is.EqualTo("""[{"validFrom":"2027-01-01T00:00:00Z","channelDepth":5.0,"underKeelClearance":1.0,"berthClearance":0.3,"turnaroundMinutes":30,"transitMinutes":60}]"""));
            Assert.That(board.Items("tides"), Has.Count.EqualTo(13));
            Assert.That(board["calls"]!.AsArray(), Is.Empty);
            Assert.That(board["closures"]!.AsArray(), Is.Empty);
        });
    }

    [Test]
    public async Task Tides_reach_one_point_past_each_side_of_the_period()
    {
        var board = await GetBoardAsync("2027-03-01T10:00:00Z", "2027-03-01T18:55:00Z");

        Assert.That(
            board.Items("tides").Select(point => point.Text("at")),
            Is.EqualTo(["2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z", "2027-03-01T18:55:00Z"]));
    }

    [Test]
    public async Task Planned_calls_show_only_while_their_visit_with_transits_overlaps_the_period()
    {
        // In the channel from 15:45, at the berth from 16:45 to 19:45, gone at 20:45.
        await PlanAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");

        Assert.Multiple(async () =>
        {
            Assert.That(await CountCallsAsync("2027-03-01T10:00:00Z", "2027-03-01T15:45:00Z"), Is.Zero);
            Assert.That(await CountCallsAsync("2027-03-01T10:00:00Z", "2027-03-01T15:46:00Z"), Is.EqualTo(1));
            Assert.That(await CountCallsAsync("2027-03-01T20:44:00Z", "2027-03-01T23:00:00Z"), Is.EqualTo(1));
            Assert.That(await CountCallsAsync("2027-03-01T20:45:00Z", "2027-03-01T23:00:00Z"), Is.Zero);
        });
    }

    [Test]
    public async Task Waiting_calls_show_in_every_period()
    {
        await CreateCallAsync();

        Assert.That(await CountCallsAsync("2030-01-01T00:00:00Z", "2030-01-02T00:00:00Z"), Is.EqualTo(1));
    }

    [Test]
    public async Task Closures_show_only_while_they_overlap_the_period()
    {
        await (await TryCloseAsync("2027-03-01T10:00:00Z", "2027-03-01T12:00:00Z")).ReadAsync(HttpStatusCode.Created);

        var during = await GetBoardAsync("2027-03-01T11:00:00Z", "2027-03-01T14:00:00Z");
        var after = await GetBoardAsync("2027-03-01T12:00:00Z", "2027-03-01T14:00:00Z");

        Assert.That(during.Items("closures").Single().Text("reason"), Is.EqualTo("Dredging"));
        Assert.That(after.Items("closures"), Is.Empty);
    }

    [TestCase("")]
    [TestCase("?from=2027-03-01T00:00:00Z")]
    [TestCase("?from=soon&to=later")]
    [TestCase("?from=2027-03-02T00:00:00Z&to=2027-03-02T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-01T00:00:01Z")]
    public async Task An_invalid_period_is_refused(string query) =>
        await (await Client.GetAsync($"/api/board{query}")).ReadProblemAsync(HttpStatusCode.BadRequest);

    [Test]
    public async Task A_period_of_31_days_with_another_offset_is_allowed()
    {
        var board = await GetBoardAsync("2027-03-01T02:00:00%2B02:00", "2027-04-01T00:00:00Z");

        Assert.That(board.Items("tides"), Has.Count.EqualTo(13));
    }

    private async Task<int> CountCallsAsync(string from, string to) => (await GetBoardAsync(from, to)).Items("calls").Count;
}

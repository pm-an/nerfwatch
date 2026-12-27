using System.Net;

namespace SlackWater.Api.Tests;

public sealed class BoardTests : ApiTest
{
    [Test]
    public async Task Shows_the_seed_on_an_empty_database()
    {
        var board = await GetBoardAsync();
        Assert.That(board["berths"]!.ToJsonString(), Does.StartWith("""[{"code":"A","length":120.0,"depth":6.5,"hasShorePower":true}"""));
        Assert.That(board["berths"]!.AsArray(), Has.Count.EqualTo(3));
        Assert.That(board["calls"]!.AsArray(), Is.Empty);
        Assert.That(
            board["rules"]!.ToJsonString(),
            Is.EqualTo("""[{"validFrom":"2027-01-01T00:00:00Z","channelDepth":5.0,"underKeelClearance":1.0,"berthClearance":0.3,"turnaroundMinutes":30,"transitMinutes":60}]"""));
    }

    [TestCase("2027-03-01T06:30:00Z", "2027-03-01T18:55:00Z", new[] { "2027-03-01T00:20:00Z", "2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z", "2027-03-01T18:55:00Z" })]
    [TestCase("2027-02-01T00:00:00Z", "2027-02-02T00:00:00Z", new[] { "2027-03-01T00:20:00Z" })]
    [TestCase("2027-03-04T03:00:00Z", "2027-03-05T00:00:00Z", new[] { "2027-03-04T02:35:00Z" })]
    public async Task Shows_the_tide_in_the_period_and_the_nearest_point_on_each_side(string from, string to, string[] expected)
    {
        var board = await GetBoardAsync(from, to);
        Assert.That(board["tides"]!.AsArray().Select(point => Text(point!, "at")), Is.EqualTo(expected));
    }

    // Planned from 08:00 to 10:00 with an hour of transit on both sides.
    [TestCase("2027-03-01T11:00:00Z", "2027-03-01T12:00:00Z", false)]
    [TestCase("2027-03-01T10:59:00Z", "2027-03-01T12:00:00Z", true)]
    [TestCase("2027-03-01T06:00:00Z", "2027-03-01T07:00:00Z", false)]
    [TestCase("2027-03-01T06:00:00Z", "2027-03-01T07:01:00Z", true)]
    public async Task Shows_a_planned_call_when_its_visit_with_transits_overlaps_the_period(string from, string to, bool isShown)
    {
        await PlanAsync(await CreateAsync(Barge()), "A", Morning);
        Assert.That((await GetBoardAsync(from, to))["calls"]!.AsArray(), Has.Count.EqualTo(isShown ? 1 : 0));
    }

    [Test]
    public async Task Shows_waiting_calls_of_any_time_and_no_cancelled_ones()
    {
        await CreateAsync(Barge("2029-01-01T00:00:00Z", name: "Later"));
        await TryCancelAsync(await CreateAsync(Barge(name: "Gone")));
        var calls = (await GetBoardAsync())["calls"]!.AsArray();
        AssertList(calls.Select(call => Text(call!, "vesselName")), "Later");
    }

    [Test]
    public async Task Shows_the_closures_that_overlap_the_period()
    {
        await TryCloseAsync("2027-03-01T00:00:00Z", "2027-03-01T01:00:00Z", "Before");
        await TryCloseAsync("2027-03-01T00:30:00Z", "2027-03-01T01:30:00Z", "Across the start");
        await TryCloseAsync("2027-03-01T02:00:00Z", "2027-03-01T03:00:00Z", "After");
        var board = await GetBoardAsync("2027-03-01T01:00:00Z", "2027-03-01T02:00:00Z");
        AssertList(board["closures"]!.AsArray().Select(closure => Text(closure!, "reason")), "Across the start");
    }

    [TestCase("")]
    [TestCase("?from=2027-03-01T00:00:00Z")]
    [TestCase("?from=yesterday&to=2027-03-02T00:00:00Z")]
    [TestCase("?from=2027-03-02T00:00:00Z&to=2027-03-02T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-01T00:00:01Z")]
    public async Task Refuses_a_bad_period(string query) =>
        await ReadProblemAsync(await Client.GetAsync("/api/board" + query), HttpStatusCode.BadRequest);

    [Test]
    public async Task Takes_31_days_in_any_offset()
    {
        var board = await GetBoardAsync("2027-03-01T02:00:00%2B02:00", "2027-04-01T00:00:00Z");
        Assert.That(board["tides"]!.AsArray(), Has.Count.EqualTo(13));
    }
}

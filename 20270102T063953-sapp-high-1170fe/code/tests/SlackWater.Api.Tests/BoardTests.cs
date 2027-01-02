using System.Net;

namespace SlackWater.Api.Tests;

public sealed class BoardTests : ApiTest
{
    private const string FirstTwoDays = "/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z";

    [Test]
    public async Task Starts_with_the_seed()
    {
        var board = await GetAsync(FirstTwoDays);

        Assert.That(Texts(board["berths"], "code"), Is.EqualTo("A, B, C"));
        Assert.That((decimal?)board["berths"]![0]!["depth"], Is.EqualTo(6.5m));
        Assert.That((bool?)board["berths"]![1]!["hasShorePower"], Is.False);
        Assert.That(board["calls"]!.AsArray(), Is.Empty);
        Assert.That(board["closures"]!.AsArray(), Is.Empty);
        var rules = board["rules"]!.AsArray().Single()!;
        Assert.That((int?)rules["turnaroundMinutes"], Is.EqualTo(30));
        Assert.That((int?)rules["transitMinutes"], Is.EqualTo(60));
        Assert.That((string?)rules["validFrom"], Is.EqualTo("2027-01-01T00:00:00Z"));
    }

    [Test]
    public async Task Gives_the_tide_points_of_the_period_and_the_nearest_on_each_side()
    {
        var board = await GetAsync("/api/board?from=2027-03-01T06:30:00Z&to=2027-03-01T18:55:00Z");

        Assert.That(
            Texts(board["tides"], "at"),
            Is.EqualTo("2027-03-01T00:20:00Z, 2027-03-01T06:30:00Z, 2027-03-01T12:45:00Z, 2027-03-01T18:55:00Z"));
    }

    [Test]
    public async Task Shows_ships_without_a_place_in_any_period_and_no_cancelled_ones()
    {
        await CreateCallAsync("Waiting");
        var cancelled = await CreateCallAsync("Cancelled");
        using var response = await Client.PostAsync(
            $"/api/calls/{cancelled["id"]}/cancel", System.Net.Http.Json.JsonContent.Create(new { expectedRevision = 1 }));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var board = await GetAsync("/api/board?from=2030-01-01T00:00:00Z&to=2030-01-02T00:00:00Z");

        Assert.That(Texts(board["calls"], "vesselName"), Is.EqualTo("Waiting"));
    }

    // The visit lasts from 15:45 to 20:45, both transits included.
    [TestCase("2027-03-01T12:00:00Z", "2027-03-01T15:45:00Z", false)]
    [TestCase("2027-03-01T12:00:00Z", "2027-03-01T15:46:00Z", true)]
    [TestCase("2027-03-01T20:44:00Z", "2027-03-01T23:00:00Z", true)]
    [TestCase("2027-03-01T20:45:00Z", "2027-03-01T23:00:00Z", false)]
    public async Task Shows_planned_ships_whose_visit_overlaps_the_period(string from, string to, bool isShown)
    {
        await PlanSuccessfullyAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");

        var board = await GetAsync($"/api/board?from={from}&to={to}");

        Assert.That(board["calls"]!.AsArray(), Has.Count.EqualTo(isShown ? 1 : 0));
    }

    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T10:00:00Z", false)]
    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T10:01:00Z", true)]
    [TestCase("2027-03-01T12:00:00Z", "2027-03-01T13:00:00Z", false)]
    public async Task Shows_closures_that_overlap_the_period(string from, string to, bool isShown)
    {
        using var added = await AddClosureAsync("2027-03-01T10:00:00Z", "2027-03-01T12:00:00Z");

        var board = await GetAsync($"/api/board?from={from}&to={to}");

        Assert.That(Texts(board["closures"], "reason"), Is.EqualTo(isShown ? "Dredging" : string.Empty));
    }

    [Test]
    public async Task Reads_any_offset()
    {
        var board = await GetAsync("/api/board?from=2027-03-01T02:20:00%2B02:00&to=2027-03-01T08:30:00%2B02:00");

        Assert.That(Texts(board["tides"], "at"), Is.EqualTo("2027-03-01T00:20:00Z, 2027-03-01T06:30:00Z"));
    }

    [TestCase("")]
    [TestCase("?from=yesterday&to=2027-03-03T00:00:00Z")]
    [TestCase("?from=2027-03-03T00:00:00Z&to=2027-03-03T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-01T00:00:01Z")]
    public async Task Refuses_an_invalid_period(string query)
    {
        using var response = await Client.GetAsync($"/api/board{query}");

        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Accepts_a_period_of_31_days_and_the_last_moments_there_are()
    {
        await GetAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-04-01T00:00:00Z");
        await GetAsync("/api/board?from=9999-12-31T00:00:00Z&to=9999-12-31T23:59:59Z");
        await GetAsync("/api/board?from=0001-01-01T00:00:00Z&to=0001-01-02T00:00:00Z");
    }
}

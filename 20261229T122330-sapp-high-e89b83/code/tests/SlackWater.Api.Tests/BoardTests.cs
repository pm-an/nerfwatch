using System.Net;
using static SlackWater.Api.Tests.HarbourApi;
using static SlackWater.Api.Tests.Lists;

namespace SlackWater.Api.Tests;

public sealed class BoardTests : ApiTest
{
    [Test]
    public async Task An_empty_database_starts_with_the_seed()
    {
        var board = await Api.BoardAsync("2027-02-15T00:00Z", "2027-03-15T00:00Z");

        var rules = board.GetProperty("rules").EnumerateArray().Single();
        Assert.That(board.Texts("berths", "code"), InOrder("A", "B", "C"));
        Assert.That(board.GetProperty("tides").GetArrayLength(), Is.EqualTo(13));
        Assert.That((rules.Number("turnaroundMinutes"), rules.Number("transitMinutes"), rules.Text("validFrom")),
            Is.EqualTo((30, 60, "2027-01-01T00:00:00Z")));
    }

    [Test]
    public async Task Shows_open_calls_always_and_planned_calls_when_their_visit_is_in_view()
    {
        await Api.CreateCallAsync(Ship("Waits elsewhere", "2030-01-01T00:00:00Z"));
        await Api.PlannedCallAsync("Leaves at midnight", "A", "2027-03-01T20:00:00Z");
        await Api.PlannedCallAsync("Leaves the channel after midnight", "B", "2027-03-01T19:00:00Z", stayMinutes: 300);
        await Api.PlannedCallAsync("Enters in the last minute", "C", "2027-03-03T00:59:00Z");
        await Api.PlannedCallAsync("Enters too late", "A", "2027-03-03T06:00:00Z");
        var cancelled = await Api.CreateCallAsync(Ship("Cancelled"));
        await ReadAsync(await Api.CancelAsync(cancelled.Id(), 1));

        var board = await Api.BoardAsync("2027-03-02T00:00Z", "2027-03-03T00:00Z");

        Assert.That(board.Texts("calls", "vesselName"),
            InAnyOrder("Waits elsewhere", "Leaves the channel after midnight", "Enters in the last minute"));
    }

    [Test]
    public async Task Shows_the_closures_that_overlap_the_period()
    {
        await Api.CloseAsync("2027-03-01T00:00Z", "2027-03-02T00:00Z", "Before");
        await Api.CloseAsync("2027-03-01T23:00Z", "2027-03-02T00:01Z", "Into");
        await Api.CloseAsync("2027-03-03T00:00Z", "2027-03-04T00:00Z", "After");

        Assert.That((await Api.BoardAsync("2027-03-02T00:00Z", "2027-03-03T00:00Z")).Texts("closures", "reason"), InOrder("Into"));
    }

    [Test]
    public async Task Shows_the_tide_up_to_the_nearest_point_on_each_side()
    {
        var board = await Api.BoardAsync("2027-03-02T00:00Z", "2027-03-02T12:00+00:00");

        Assert.That(board.Texts("tides", "at"),
            InOrder("2027-03-01T18:55:00Z", "2027-03-02T01:05:00Z", "2027-03-02T07:15:00Z", "2027-03-02T13:30:00Z"));
    }

    [TestCase("")]
    [TestCase("?from=2027-03-01")]
    [TestCase("?from=2027-03-01&to=2027-03-01")]
    [TestCase("?from=2027-03-02&to=2027-03-01")]
    [TestCase("?from=2027-03-01&to=2027-04-01T00:00:01Z")]
    [TestCase("?from=yesterday&to=2027-03-01")]
    public async Task An_invalid_period_is_refused(string query) =>
        await ReadProblemAsync(await Api.Client.GetAsync($"/api/board{query}"), HttpStatusCode.BadRequest);

    [TestCase("0001-01-01", "0001-01-02")]
    [TestCase("9999-12-30", "9999-12-31T23:59:59.9999999Z")]
    public async Task The_edges_of_time_are_a_period_like_any_other(string from, string to)
    {
        await Api.PlannedCallAsync("Alba", "A", MorningArrival);

        Assert.That((await Api.BoardAsync(from, to)).GetProperty("calls").GetArrayLength(), Is.Zero);
    }
}

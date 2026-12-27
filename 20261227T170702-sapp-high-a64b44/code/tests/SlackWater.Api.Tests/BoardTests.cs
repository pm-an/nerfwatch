using SlackWater.Application.Calls;

namespace SlackWater.Api.Tests;

public sealed class BoardTests : ApiTest
{
    [Test]
    public async Task Empty_database_gets_the_seed()
    {
        var board = await Api.BoardAsync("2027-02-28T00:00Z", "2027-03-05T00:00Z");

        Assert.That(board.Berths.Select(berth => (berth.Code, berth.Length, berth.Depth, berth.HasShorePower)), Is.EqualTo(new[]
        {
            ("A", 120m, 6.5m, true), ("B", 90m, 5.0m, false), ("C", 180m, 9.0m, true),
        }));
        Assert.That(board.Tides, Has.Count.EqualTo(13));
        var rules = board.Rules.Single();
        Assert.That(
            (rules.ValidFrom, rules.ChannelDepth, rules.UnderKeelClearance, rules.BerthClearance, rules.TurnaroundMinutes, rules.TransitMinutes),
            Is.EqualTo((Utc("2027-01-01"), 5.0m, 1.0m, 0.3m, 30, 60)));
        Assert.That(board.Calls, Is.Empty);
        Assert.That(board.Closures, Is.Empty);
    }

    [Test]
    public async Task Tides_go_one_point_past_the_period_on_each_side()
    {
        var board = await Api.BoardAsync("2027-03-01T06:30Z", "2027-03-01T18:55Z");

        Assert.That(
            board.Tides.Select(point => point.At),
            Is.EqualTo(new[] { Utc("2027-03-01 00:20"), Utc("2027-03-01 06:30"), Utc("2027-03-01 12:45"), Utc("2027-03-01 18:55") }));
    }

    [TestCase("2027-03-01T00:00Z", "2027-03-01T07:00Z", false, TestName = "Period ends when the inbound transit starts")]
    [TestCase("2027-03-01T00:00Z", "2027-03-01T07:01Z", true, TestName = "Period ends in the inbound transit")]
    [TestCase("2027-03-01T11:59Z", "2027-03-01T20:00Z", true, TestName = "Period starts in the outbound transit")]
    [TestCase("2027-03-01T12:00Z", "2027-03-01T20:00Z", false, TestName = "Period starts when the outbound transit ends")]
    public async Task Planned_calls_are_shown_when_their_visit_is_in_the_period(string from, string to, bool shown)
    {
        await Api.PlanAsync(await Api.CreateCallAsync("2027-03-01T08:00Z"), "A", "2027-03-01T08:00Z");

        Assert.That((await Api.BoardAsync(from, to)).Calls, Has.Count.EqualTo(shown ? 1 : 0));
    }

    [Test]
    public async Task Calls_without_a_valid_plan_are_always_shown_and_cancelled_ones_never()
    {
        var waiting = await Api.CreateCallAsync("2027-03-01T17:00Z");
        var closed = await Api.PlanAsync(await Api.CreateCallAsync("2027-03-01T08:00Z"), "A", "2027-03-01T08:00Z");
        await Api.TryCloseAsync("2027-03-01T07:00Z", "2027-03-01T08:00Z");
        var cancelled = await Api.CreateCallAsync("2027-03-01T08:00Z");
        await Api.TryCancelAsync(cancelled.Id, cancelled.Revision);

        var board = await Api.BoardAsync("2028-01-01T00:00Z", "2028-01-03T00:00Z");

        Assert.That(board.Calls.Select(call => call.Id), Is.EqualTo(new[] { closed.Id, waiting.Id }));
    }

    [TestCase("2027-03-01T09:00Z", "2027-03-01T10:00Z", false)]
    [TestCase("2027-03-01T09:00Z", "2027-03-01T10:01Z", true)]
    [TestCase("2027-03-01T11:59Z", "2027-03-01T13:00Z", true)]
    [TestCase("2027-03-01T12:00Z", "2027-03-01T13:00Z", false)]
    public async Task Closures_are_shown_when_they_overlap_the_period(string from, string to, bool shown)
    {
        await Api.TryCloseAsync("2027-03-01T10:00Z", "2027-03-01T12:00Z");

        Assert.That((await Api.BoardAsync(from, to)).Closures, Has.Count.EqualTo(shown ? 1 : 0));
    }

    [TestCase("", "2027-03-01T00:00Z")]
    [TestCase("2027-03-01T00:00Z", "")]
    [TestCase("yesterday", "2027-03-01T00:00Z")]
    [TestCase("2027-03-01T00:00Z", "2027-03-01T00:00Z")]
    [TestCase("2027-03-01T00:00Z", "2027-04-01T00:01Z")]
    [TestCase("0001-01-01T00:00:00+14:00", "0001-01-02T00:00Z")]
    public async Task Impossible_periods_are_refused(string from, string to) =>
        await HarbourApi.ReadProblemAsync(await Api.Client.GetAsync(HarbourApi.BoardAddress(from, to)), 400);

    [TestCase("2027-03-01T00:00Z", "2027-04-01T00:00Z", TestName = "Period of exactly 31 days")]
    [TestCase("0001-01-01T00:00Z", "0001-01-02T00:00Z", TestName = "Period at the start of the calendar")]
    [TestCase("9999-12-30T00:00Z", "9999-12-31T23:59:59.9999999Z", TestName = "Period at the end of the calendar")]
    public async Task Unusual_periods_are_served(string from, string to)
    {
        await Api.PlanAsync(await Api.CreateCallAsync("2027-03-01T08:00Z"), "A", "2027-03-01T08:00Z");

        Assert.That((await Api.BoardAsync(from, to)).Berths, Has.Count.EqualTo(3));
    }

    [Test]
    public async Task Times_are_answered_in_utc_whatever_offset_was_asked()
    {
        CallResponse call = await Api.CreateCallAsync("2027-03-01T10:00:00+02:00");

        var body = await Api.Client.GetStringAsync(HarbourApi.BoardAddress("2027-03-01T02:00:00+02:00", "2027-03-03T00:00Z"));

        Assert.That(call.RequestedArrival.Offset, Is.EqualTo(TimeSpan.Zero));
        Assert.That(body, Does.Contain("\"requestedArrival\":\"2027-03-01T08:00:00Z\""));
    }
}

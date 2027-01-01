using System.Net;
using System.Text.Json;

namespace SlackWater.Api.Tests;

public class BoardTests : ApiTest
{
    [Test]
    public async Task New_database_has_the_seed()
    {
        var board = await BoardAsync("2027-03-01T00:00:00Z", "2027-03-03T00:00:00Z");

        Assert.Multiple(() =>
        {
            Assert.That(
                board.GetProperty("berths").GetRawText(),
                Is.EqualTo("""[{"code":"A","length":120,"depth":6.5,"hasShorePower":true},{"code":"B","length":90,"depth":5.0,"hasShorePower":false},{"code":"C","length":180,"depth":9.0,"hasShorePower":true}]"""));
            Assert.That(
                board.GetProperty("rules").GetRawText(),
                Is.EqualTo("""[{"validFrom":"2027-01-01T00:00:00Z","channelDepth":5.0,"underKeelClearance":1.0,"berthClearance":0.3,"turnaroundMinutes":30,"transitMinutes":60}]"""));
            Assert.That(board.GetProperty("calls").GetArrayLength(), Is.Zero);
            Assert.That(board.GetProperty("closures").GetArrayLength(), Is.Zero);
        });
    }

    [TestCase("2027-03-01T13:00:00Z", "2027-03-01T18:00:00Z", "2027-03-01T12:45:00Z", "2027-03-01T18:55:00Z")]
    [TestCase("2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z", "2027-03-01T00:20:00Z", "2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z")]
    [TestCase("2027-02-20T00:00:00Z", "2027-02-21T00:00:00Z", "2027-03-01T00:20:00Z")]
    [TestCase("2028-01-01T00:00:00Z", "2028-01-02T00:00:00Z", "2027-03-04T02:35:00Z")]
    public async Task Tides_are_the_points_in_the_period_and_one_on_each_side(string from, string to, params string[] expected)
    {
        var tides = (await BoardAsync(from, to)).GetProperty("tides");

        Assert.That(tides.EnumerateArray().Select(tide => tide.GetProperty("at").GetString()), Is.EqualTo(expected));
    }

    [TestCase("2027-03-01T05:00:00Z", "2027-03-01T07:01:00Z", true)]
    [TestCase("2027-03-01T05:00:00Z", "2027-03-01T07:00:00Z", false)]
    [TestCase("2027-03-01T11:59:00Z", "2027-03-01T20:00:00Z", true)]
    [TestCase("2027-03-01T12:00:00Z", "2027-03-01T20:00:00Z", false)]
    public async Task Planned_call_is_on_the_board_while_its_transits_overlap_the_period(string from, string to, bool visible)
    {
        var planned = await CreateAsync(NewCall());
        await PlanAsync(planned, "A", "2027-03-01T08:00:00Z");
        var waiting = await CreateAsync(NewCall(requestedArrival: "2031-01-01T00:00:00Z"));

        var calls = (await BoardAsync(from, to)).GetProperty("calls").EnumerateArray().Select(call => call.GetProperty("id").GetGuid());

        Assert.That(calls, Is.EquivalentTo(visible ? [planned, waiting] : new[] { waiting }));
    }

    [Test]
    public async Task Closures_are_on_the_board_while_they_overlap_the_period()
    {
        await AddClosureAsync("2027-03-01T08:00:00Z", "2027-03-01T10:00:00Z");

        var during = await BoardAsync("2027-03-01T09:59:00Z", "2027-03-01T12:00:00Z");
        var after = await BoardAsync("2027-03-01T10:00:00Z", "2027-03-01T12:00:00Z");

        Assert.Multiple(() =>
        {
            Assert.That(during.GetProperty("closures")[0].GetProperty("reason").GetString(), Is.EqualTo("Dredging"));
            Assert.That(after.GetProperty("closures").GetArrayLength(), Is.Zero);
        });
    }

    [TestCase("")]
    [TestCase("?from=2027-03-01T00:00:00Z")]
    [TestCase("?from=yesterday&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-01T00:00:01Z")]
    public async Task Invalid_period_is_a_400(string query) =>
        await SendAsync(HttpMethod.Get, $"/api/board{query}", expected: HttpStatusCode.BadRequest);

    [TestCase("2027-03-01T00:00:00Z", "2027-04-01T00:00:00Z")]
    [TestCase("0001-01-01T00:00:00Z", "0001-01-02T00:00:00Z")]
    [TestCase("9999-12-31T00:00:00Z", "9999-12-31T23:59:59.9999999Z")]
    public async Task Any_period_of_at_most_31_days_is_answered(string from, string to) => await BoardAsync(from, to);

    private Task<JsonElement> BoardAsync(string from, string to) => GetAsync($"/api/board?from={from}&to={to}");
}

using System.Net;
using System.Net.Http.Json;
using SlackWater.Application.Board;
using SlackWater.Application.Closures;
using SlackWater.Domain;

namespace SlackWater.Api.Tests;

internal sealed class BoardTests : ApiTest
{
    private static readonly decimal[] HeightsAroundTheDay = [4.4m, 0.8m, 4.2m];

    [Test]
    public async Task Board_ShowsTheSeedWithTheTidePointsAroundThePeriod()
    {
        var board = await GetBoardAsync("2027-03-01T07:00:00Z", "2027-03-01T18:00:00Z");

        Assert.Multiple(() =>
        {
            Assert.That(board.Berths, Is.EqualTo(new Berth[] { new("A", 120, 6.5m, true), new("B", 90, 5, false), new("C", 180, 9, true) }));
            Assert.That(board.Tides.Select(point => point.Height), Is.EqualTo(HeightsAroundTheDay));
            var rules = new RulesResponse(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero), 5, 1, 0.3m, 30, 60);
            Assert.That(board.Rules, Is.EqualTo(new[] { rules }));
        });
    }

    [Test]
    public async Task Board_ShowsPlannedCallsOnlyWhileTheyMoveOrStay()
    {
        // In the channel from 15:45 and out of it at 20:45.
        var planned = await Api.PlanAsync(await Api.CreateCallAsync(), "B", "2027-03-01T16:45:00Z");

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(await ShownAsync("2027-03-01T10:00:00Z", "2027-03-01T15:45:00Z"), Is.Empty);
            Assert.That(await ShownAsync("2027-03-01T10:00:00Z", "2027-03-01T15:46:00Z"), Is.EqualTo(new[] { planned.Id }));
            Assert.That(await ShownAsync("2027-03-01T20:44:00Z", "2027-03-02T10:00:00Z"), Is.EqualTo(new[] { planned.Id }));
            Assert.That(await ShownAsync("2027-03-01T20:45:00Z", "2027-03-02T10:00:00Z"), Is.Empty);
        });

        async Task<IEnumerable<Guid>> ShownAsync(string from, string to) =>
            (await GetBoardAsync(from, to)).Calls.Select(call => call.Id);
    }

    [Test]
    public async Task Board_ShowsWaitingCallsInEveryPeriodAndNoCancelledOnes()
    {
        var waiting = await Api.CreateCallAsync();
        await Api.CancelAsync(await Api.CreateCallAsync());

        var board = await GetBoardAsync("2030-01-01", "2030-01-02");

        Assert.That(board.Calls, Is.EqualTo(new[] { waiting }));
    }

    [TestCase("")]
    [TestCase("?from=2027-03-01T00:00:00Z")]
    [TestCase("?from=soon&to=later")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-01T00:00:01Z")]
    public async Task Board_RefusesAnImpossiblePeriod(string query) =>
        await HarbourApi.ReadProblemAsync(await Api.Client.GetAsync($"/api/board{query}"), HttpStatusCode.BadRequest);

    [Test]
    public async Task Closure_SendsCallsBackThatMoveWhileItLasts()
    {
        var moving = await Api.PlanAsync(await Api.CreateCallAsync(), "B", "2027-03-01T16:45:00Z");
        var lying = await Api.PlanAsync(await Api.CreateCallAsync("2027-03-01T08:00:00Z", 540), "A", "2027-03-01T08:00:00Z");

        // Both ships are in the harbour, but only the first one is in the channel.
        var closed = await CloseAsync("2027-03-01T15:00:00Z", "2027-03-01T16:00:00Z", "Fog");

        var expected = moving with { Status = CallStatus.NeedsReplan, Revision = 3 };
        Assert.That(closed.AffectedCalls, Is.EqualTo(new[] { expected }));
        var board = await GetBoardAsync("2027-03-01T00:00:00Z", "2027-03-02T00:00:00Z");
        Assert.That(board.Calls, Is.EquivalentTo(new[] { expected, lying }));
        Assert.That(board.Closures.Single(), Is.EqualTo(closed.Closure));

        var next = await Api.CreateCallAsync();
        Assert.That((await Api.PutPlanAsync(next, "B", "2027-03-01T17:00:00Z")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [TestCase("2027-03-01T16:00:00Z", "2027-03-01T16:00:00Z", "Fog")]
    [TestCase("2027-03-01T16:00:00Z", "2027-03-01T17:00:00Z", "")]
    public async Task Closure_RefusesInvalidInput(string from, string to, string reason)
    {
        var response = await Api.Client.PostAsJsonAsync("/api/closures", new { from, to, reason });

        await HarbourApi.ReadProblemAsync(response, HttpStatusCode.BadRequest);
    }

    private Task<BoardResponse> GetBoardAsync(string from, string to) =>
        Api.GetAsync<BoardResponse>($"/api/board?from={from}&to={to}");

    private async Task<AddClosureResponse> CloseAsync(string from, string to, string reason)
    {
        var response = await Api.Client.PostAsJsonAsync("/api/closures", new { from, to, reason });
        return await HarbourApi.ReadAsync<AddClosureResponse>(response, HttpStatusCode.Created);
    }
}

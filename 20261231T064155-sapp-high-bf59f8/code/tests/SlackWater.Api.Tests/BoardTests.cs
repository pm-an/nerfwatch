using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public class BoardTests : ApiTest
{
    private const string FirstTwoDays = "/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z";

    [Test]
    public async Task TheDatabaseAnswersAndStartsWithTheSeed()
    {
        var health = await Api.Client.GetAsync(new Uri("/health", UriKind.Relative));
        var board = await Api.GetAsync("/api/board?from=2027-03-01T07:00:00Z&to=2027-03-01T13:00:00Z");

        string[] expected1 = ["A", "B", "C"];
        string[] expected2 = ["2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z", "2027-03-01T18:55:00Z"];
        Assert.Multiple(() =>
        {
            Assert.That(health.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(Texts(board, "berths", "code"), Is.EqualTo(expected1));
            Assert.That(
                Texts(board, "tides", "at"),
                Is.EqualTo(expected2));
            Assert.That(board.GetProperty("rules")[0].GetProperty("transitMinutes").GetInt32(), Is.EqualTo(60));
        });
    }

    [TestCase("2027-03-01T18:00:00Z", "2027-03-02T00:00:00Z", true)]
    [TestCase("2027-03-01T20:45:00Z", "2027-03-02T00:00:00Z", false)]
    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T15:45:00Z", false)]
    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T15:50:00Z", true)]
    public async Task APlannedCallShowsWhileItsVisitOverlapsThePeriod(string from, string to, bool shown)
    {
        // In the channel from 15:45 and, after three hours at the berth, until 20:45.
        await Api.ReadAsync(await Api.PlanAsync(await Api.CreateCallAsync(), "B", "2027-03-01T16:45:00Z"));

        var board = await Api.GetAsync($"/api/board?from={from}&to={to}");

        Assert.That(board.GetProperty("calls").GetArrayLength(), Is.EqualTo(shown ? 1 : 0));
    }

    [Test]
    public async Task AClosureSendsTheShipsInItsWayBackToBePlannedAgain()
    {
        var call = await Api.CreateCallAsync();
        await Api.ReadAsync(await Api.PlanAsync(call, "B", "2027-03-01T16:45:00Z"));

        var duringStay = await CloseAsync("2027-03-01T17:00:00Z", "2027-03-01T19:00:00Z");
        var duringTransit = await CloseAsync("2027-03-01T16:00:00Z", "2027-03-01T16:05:00Z");

        var affected = duringTransit.GetProperty("affectedCalls");
        Assert.Multiple(async () =>
        {
            Assert.That(duringStay.GetProperty("affectedCalls").GetArrayLength(), Is.Zero);
            Assert.That(affected[0].GetProperty("status").GetString(), Is.EqualTo("NeedsReplan"));
            Assert.That(affected[0].GetProperty("plannedBerth").GetString(), Is.EqualTo("B"));
            Assert.That(affected[0].GetProperty("revision").GetInt32(), Is.EqualTo(3));
            Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(3));
        });

        // The ship that lost its place no longer blocks others.
        var other = await Api.CreateCallAsync(draught: 3, stayMinutes: 120);
        await Api.ReadAsync(await Api.PlanAsync(other, "B", "2027-03-01T20:00:00Z"));
    }

    [Test]
    public async Task TheDayPlanIsProposedWithoutSavingAndSavedAsAWhole()
    {
        var first = await Api.CreateCallAsync(priority: 5);
        await Api.CreateCallAsync(name: "Skua");
        var tooDeep = await Api.CreateCallAsync(draught: 30, priority: 2);

        var proposal = await Api.GetAsync("/api/day-plan");

        var stays = proposal.GetProperty("stays").EnumerateArray().ToArray();
        Assert.Multiple(async () =>
        {
            Assert.That(stays, Has.Length.EqualTo(2));
            Assert.That(proposal.GetProperty("leftOut")[0].GetString(), Is.EqualTo(Api.Id(tooDeep)));
            Assert.That(proposal.GetProperty("cost").GetInt32(), Is.GreaterThan(2 * 4320));
            Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(3));
        });

        var saved = await Api.ReadAsync(await Api.Client.PutAsJsonAsync("/api/day-plan", new { stays }));
        Assert.Multiple(async () =>
        {
            Assert.That(Texts(saved, "calls", "id"), Is.EqualTo(stays.Select(stay => stay.GetProperty("callId").GetString())));
            Assert.That(Texts(saved, "calls", "status"), Has.All.EqualTo("Planned"));
            Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(5));
        });
        Assert.That(saved.GetProperty("calls").EnumerateArray().Select(Api.Id), Does.Contain(Api.Id(first)));
    }

    [Test]
    public async Task TwoPlannedShipsMaySwapInOneRequest()
    {
        var one = await Api.CreateCallAsync(draught: 3);
        var two = await Api.CreateCallAsync(draught: 3);
        await Api.ReadAsync(await Api.PlanAsync(one, "A", "2027-03-01T05:00:00Z"));
        await Api.ReadAsync(await Api.PlanAsync(two, "B", "2027-03-01T13:00:00Z"));

        var response = await SaveAsync(Stay(one, "B", "2027-03-01T13:00:00Z", 2), Stay(two, "A", "2027-03-01T05:00:00Z", 2));

        Assert.That((await Api.ReadAsync(response)).GetProperty("calls").GetArrayLength(), Is.EqualTo(2));
    }

    [Test]
    public async Task OneBadStaySavesNoneAndListsEveryBrokenRuleOnce()
    {
        var one = await Api.CreateCallAsync(draught: 3);
        var two = await Api.CreateCallAsync(draught: 3);
        var three = await Api.CreateCallAsync(draught: 3);

        var broken = await Api.ProblemAsync(
            await SaveAsync(
                Stay(one, "A", "2027-03-01T05:00:00Z", 1),
                Stay(two, "A", "2027-03-01T05:00:00Z", 1),
                Stay(three, "C", "2027-03-05T05:00:00Z", 1)),
            HttpStatusCode.UnprocessableEntity);

        string[] expected3 = ["berth.occupied", "channel.busy", "tide.unknown"];
        Assert.Multiple(async () =>
        {
            Assert.That(
                broken.GetProperty("violations").EnumerateArray().Select(code => code.GetString()),
                Is.EquivalentTo(expected3));
            Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(3));
        });
    }

    [Test]
    public async Task ADayPlanIsCheckedForInputThenCallsThenRevisions()
    {
        var call = await Api.CreateCallAsync();
        var stay = Stay(call, "B", "2027-03-01T16:45:00Z", 1);
        var unknown = new { callId = Guid.NewGuid(), berth = "B", arrival = "2027-03-01T16:45:00Z", expectedRevision = 1 };

        await Api.ProblemAsync(await SaveAsync(), HttpStatusCode.BadRequest);
        await Api.ProblemAsync(await SaveAsync(stay, stay), HttpStatusCode.BadRequest);
        await Api.ProblemAsync(await SaveAsync(stay, null!), HttpStatusCode.BadRequest);
        await Api.ProblemAsync(await SaveAsync(Stay(call, "Z", "2027-03-01T16:45:00Z", 1), unknown), HttpStatusCode.BadRequest);
        await Api.ProblemAsync(await SaveAsync(Stay(call, "B", "2027-03-01T16:45:00Z", 9), unknown), HttpStatusCode.NotFound);
        await Api.ProblemAsync(await SaveAsync(Stay(call, "B", "2027-03-01T12:00:00Z", 9)), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task ExtremeCallsAndClosuresDoNotStopTheOthers()
    {
        var ordinary = await Api.CreateCallAsync();
        var last = await Api.CreateCallAsync(requested: "9999-12-31T23:59:59.9999999Z", stayMinutes: 20160);
        var first = await Api.CreateCallAsync(requested: "0001-01-01T00:00:00Z", draught: 1e27);
        await CloseAsync("0001-01-01T00:00:00Z", "0001-01-02T00:00:00Z");
        await CloseAsync("9999-12-31T00:00:00Z", "9999-12-31T23:59:59Z");

        foreach (var call in new[] { ordinary, last, first })
        {
            await Api.GetAsync($"/api/calls/{Api.Id(call)}/suggestion");
        }

        var proposal = await Api.GetAsync("/api/day-plan");
        var board = await Api.GetAsync(FirstTwoDays);
        await Api.GetAsync("/api/board?from=9999-12-01T00:00:00Z&to=9999-12-31T23:59:59Z");
        await Api.GetAsync("/api/board?from=0001-01-01T00:00:00Z&to=0001-01-02T00:00:00Z");
        await Api.ProblemAsync(await Api.PlanAsync(last, "B", "9999-12-31T23:59:59Z"), HttpStatusCode.UnprocessableEntity);

        Assert.Multiple(() =>
        {
            Assert.That(proposal.GetProperty("stays").GetArrayLength(), Is.EqualTo(1));
            Assert.That(board.GetProperty("calls").GetArrayLength(), Is.EqualTo(3));
        });
    }

    private async Task<JsonElement> CloseAsync(string from, string to) => await Api.ReadAsync(
        await Api.Client.PostAsJsonAsync("/api/closures", new { from, to, reason = "Fog" }), HttpStatusCode.Created);

    private Task<HttpResponseMessage> SaveAsync(params object[] stays) =>
        Api.Client.PutAsJsonAsync("/api/day-plan", new { stays });

    private static object Stay(JsonElement call, string berth, string arrival, int expectedRevision) =>
        new { callId = Api.Id(call), berth, arrival, expectedRevision };

    private static IEnumerable<string?> Texts(JsonElement answer, string list, string field) =>
        answer.GetProperty(list).EnumerateArray().Select(item => item.GetProperty(field).GetString());
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public class HarbourTests : ApiTest
{
    private const string Period = "/api/board?from=2027-03-01T06:00:00Z&to=2027-03-01T13:00:00Z";

    [Test]
    public async Task TheBoardShowsTheSeedAndTheNearestTidesAroundThePeriod()
    {
        var board = await GetAsync(Period);

        using var scope = Assert.EnterMultipleScope();
        Assert.That(board.GetProperty("berths").EnumerateArray().Select(berth => Text(berth, "code")), Is.EqualTo((string[])["A", "B", "C"]));
        Assert.That(
            board.GetProperty("tides").EnumerateArray().Select(point => Text(point, "at")),
            Is.EqualTo((string[])["2027-03-01T00:20:00Z", "2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z", "2027-03-01T18:55:00Z"]));
        Assert.That(board.GetProperty("rules")[0].GetProperty("transitMinutes").GetInt32(), Is.EqualTo(60));
    }

    [Test]
    public async Task TheBoardShowsStaysWhoseTransitsReachThePeriod()
    {
        var reaching = await CreateAsync(Ship(At(1, 6), name: "Reaching"));
        await ReadAsync(await PlanAsync(reaching, "A", At(1, 2, 30)));
        var over = await CreateAsync(Ship(At(1, 6), name: "Over"));
        await ReadAsync(await PlanAsync(over, "C", At(1, 14)));
        var cancelled = await CreateAsync(Ship(At(1, 6), name: "Cancelled"));
        await ReadAsync(await Client.PostAsJsonAsync($"/api/calls/{Id(cancelled)}/cancel", new { expectedRevision = 1 }));

        var board = await GetAsync(Period);

        Assert.That(board.GetProperty("calls").EnumerateArray().Select(call => Text(call, "vesselName")), Is.EqualTo((string[])["Reaching"]));
    }

    [TestCase("/api/board")]
    [TestCase("/api/board?from=2027-03-02T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("/api/board?from=2027-03-01T00:00:00Z&to=2027-04-01T00:00:01Z")]
    [TestCase("/api/board?from=soon&to=2027-03-01T00:00:00Z")]
    public async Task TheBoardRefusesABadPeriod(string path) =>
        await ProblemAsync(await Client.GetAsync(new Uri(path, UriKind.Relative)), HttpStatusCode.BadRequest);

    [Test]
    public async Task AClosureSendsHitCallsBackForANewPlan()
    {
        var hit = await CreateAsync(Ship(At(1, 6), name: "Hit"));
        await ReadAsync(await PlanAsync(hit, "A", At(1, 6)));
        var clear = await CreateAsync(Ship(At(1, 8), name: "Clear"));
        await ReadAsync(await PlanAsync(clear, "C", At(1, 8)));

        var answer = await ReadAsync(
            await Client.PostAsJsonAsync("/api/closures", new { from = At(1, 5), to = At(1, 6), reason = "Dredging" }),
            HttpStatusCode.Created);

        var affected = answer.GetProperty("affectedCalls");
        using var scope = Assert.EnterMultipleScope();
        Assert.That(affected.GetArrayLength(), Is.EqualTo(1));
        Assert.That((Text(affected[0], "id"), Text(affected[0], "status"), Text(affected[0], "plannedBerth")), Is.EqualTo((Id(hit), "NeedsReplan", "A")));
        Assert.That(Text((await GetAsync($"/api/calls/{Id(hit)}/history"))[0], "kind"), Is.EqualTo("ClosureAffected"));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(5));
    }

    [Test]
    public async Task AProposalSavesNothingAndCanBeAccepted()
    {
        await CreateAsync(Ship(At(1, 6), priority: 1));
        await CreateAsync(Ship(At(1, 6), priority: 5));

        var proposal = await GetAsync("/api/day-plan");
        var eventsAfterProposal = await CountAsync("call_events");
        var saved = await ReadAsync(await Client.PutAsJsonAsync("/api/day-plan", new { stays = proposal.GetProperty("stays") }));

        using var scope = Assert.EnterMultipleScope();
        Assert.That(eventsAfterProposal, Is.EqualTo(2));
        // One channel: the less urgent ship waits for one transit.
        Assert.That(proposal.GetProperty("cost").GetInt32(), Is.EqualTo(60));
        Assert.That(
            saved.GetProperty("calls").EnumerateArray().Select(call => Text(call, "id")),
            Is.EqualTo(proposal.GetProperty("stays").EnumerateArray().Select(stay => Text(stay, "callId"))));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(4));
        Assert.That((await GetAsync("/api/day-plan")).GetProperty("stays").GetArrayLength(), Is.Zero);
    }

    [Test]
    public async Task TwoPlannedCallsCanSwapPlaces()
    {
        var first = await CreateAsync(Ship(At(1, 6)));
        var second = await CreateAsync(Ship(At(1, 8)));
        await ReadAsync(await PlanAsync(first, "A", At(1, 6)));
        await ReadAsync(await PlanAsync(second, "C", At(1, 8)));

        var saved = await Client.PutAsJsonAsync("/api/day-plan", new
        {
            stays = new[] { Stay(first, "C", At(1, 8), 2), Stay(second, "A", At(1, 6), 2) },
        });

        await ReadAsync(saved);
    }

    [Test]
    public async Task SavesAllStaysOrNone()
    {
        var first = await CreateAsync(Ship(At(1, 6)));
        var second = await CreateAsync(Ship(At(1, 6), draught: 20));

        var refused = await Client.PutAsJsonAsync("/api/day-plan", new
        {
            stays = new[] { Stay(first, "A", At(1, 6), 1), Stay(second, "A", At(1, 6), 1) },
        });

        var violations = (await ProblemAsync(refused, HttpStatusCode.UnprocessableEntity)).GetProperty("violations");
        using var scope = Assert.EnterMultipleScope();
        Assert.That(
            violations.EnumerateArray().Select(code => code.GetString()),
            Is.EquivalentTo((string[])["berth.occupied", "channel.busy", "channel.depth", "berth.depth"]));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(2));
    }

    [TestCase("{}")]
    [TestCase("""{"stays":[]}""")]
    [TestCase("""{"stays":null}""")]
    [TestCase("""{"stays":[null]}""")]
    [TestCase("""{"stays":[{"callId":"6f1c1d8e-0000-4000-8000-000000000001","berth":null,"arrival":"2027-03-01T06:00:00Z","expectedRevision":1}]}""")]
    public async Task RefusesADayPlanWithoutProperStays(string body) =>
        await ProblemAsync(await SendJsonAsync(HttpMethod.Put, "/api/day-plan", body), HttpStatusCode.BadRequest);

    [Test]
    public async Task RefusesTheSameCallTwiceAndUnknownCalls()
    {
        var call = await CreateAsync(Ship(At(1, 6)));
        var twice = new { stays = new[] { Stay(call, "A", At(1, 6), 1), Stay(call, "C", At(2, 6), 1) } };
        var unknown = new { stays = new[] { new { callId = Guid.NewGuid(), berth = "A", arrival = At(1, 6), expectedRevision = 1 } } };

        await ProblemAsync(await Client.PutAsJsonAsync("/api/day-plan", twice), HttpStatusCode.BadRequest);
        await ProblemAsync(await Client.PutAsJsonAsync("/api/day-plan", unknown), HttpStatusCode.NotFound);
        await ProblemAsync(await Client.PutAsJsonAsync("/api/day-plan", new { stays = new[] { Stay(call, "A", At(1, 6), 9) } }), HttpStatusCode.Conflict);
    }

    private static object Stay(JsonElement call, string berth, DateTimeOffset arrival, int revision) =>
        new { callId = Id(call), berth, arrival, expectedRevision = revision };
}

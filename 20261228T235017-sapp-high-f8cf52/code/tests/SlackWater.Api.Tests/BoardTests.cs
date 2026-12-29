using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class BoardTests : ApiTest
{
    [Test]
    public async Task StartsWithTheSeededHarbour()
    {
        var board = await GetAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-02T00:00:00Z");

        Assert.Multiple(() =>
        {
            Assert.That(Strings(board.GetProperty("berths"), "code"), Is.EqualTo(Texts("A", "B", "C")));
            Assert.That(board.GetProperty("rules")[0].GetProperty("transitMinutes").GetInt32(), Is.EqualTo(60));
            // Four points in the day and the next one; there is none before.
            Assert.That(board.GetProperty("tides").GetArrayLength(), Is.EqualTo(5));
        });
    }

    [Test]
    public async Task ShowsPlannedVisitsThatTouchThePeriodAndEveryCallStillToPlan()
    {
        var planned = await CreateCallAsync(NewCall("Planned"));
        await ReadAsync(await PlanAsync(planned, "A", "2027-03-01T06:00:00Z"));
        await CreateCallAsync(NewCall("Waiting", "2027-03-03T06:00:00Z"));
        var cancelled = await CreateCallAsync(NewCall("Cancelled"));
        await ReadAsync(await Client.PostAsJsonAsync($"/api/calls/{Id(cancelled)}/cancel", new { expectedRevision = 1 }));

        // The way out of the planned call runs from 09:00 to 10:00.
        var touching = await GetAsync("/api/board?from=2027-03-01T09:59:00Z&to=2027-03-02T00:00:00Z");
        var after = await GetAsync("/api/board?from=2027-03-01T10:00:00Z&to=2027-03-02T00:00:00Z");

        Assert.Multiple(() =>
        {
            Assert.That(Strings(touching.GetProperty("calls"), "vesselName"), Is.EquivalentTo(Texts("Planned", "Waiting")));
            Assert.That(Strings(after.GetProperty("calls"), "vesselName"), Is.EqualTo(Texts("Waiting")));
        });
    }

    [TestCase("")]
    [TestCase("?from=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-02T00:00:00Z&to=2027-03-02T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-02T00:00:00Z")]
    [TestCase("?from=noon&to=2027-03-02T00:00:00Z")]
    public async Task RefusesAnInvalidPeriod(string query) =>
        await ProblemAsync(
            await Client.GetAsync(new Uri($"/api/board{query}", UriKind.Relative)), HttpStatusCode.BadRequest);

    [Test]
    public async Task MovesCallsInTransitDuringAClosureToReplan()
    {
        var hit = await CreateCallAsync(NewCall("Hit"));
        await ReadAsync(await PlanAsync(hit, "A", "2027-03-01T06:00:00Z"));
        var spared = await CreateCallAsync(NewCall("Spared"));
        await ReadAsync(await PlanAsync(spared, "C", "2027-03-01T07:00:00Z"));

        // Spared starts its way in when the closure ends; Hit is on its way in.
        var closure = await ReadAsync(
            await Client.PostAsJsonAsync(
                "/api/closures",
                new { from = "2027-03-01T05:30:00Z", to = "2027-03-01T06:00:00Z", reason = "Fog" }),
            HttpStatusCode.Created);

        var affected = closure.GetProperty("affectedCalls");
        Assert.Multiple(() =>
        {
            Assert.That(Strings(affected, "vesselName"), Is.EqualTo(Texts("Hit")));
            Assert.That(affected[0].GetProperty("status").GetString(), Is.EqualTo("NeedsReplan"));
            Assert.That(affected[0].GetProperty("plannedBerth").GetString(), Is.EqualTo("A"));
            Assert.That(affected[0].GetProperty("revision").GetInt32(), Is.EqualTo(3));
        });
        Assert.That(await CountAsync("call_events"), Is.EqualTo(5));
    }

    [TestCase("""{"from":"2027-03-01T06:00:00Z","to":"2027-03-01T06:00:00Z","reason":"Fog"}""")]
    [TestCase("""{"from":"2027-03-01T06:00:00Z","to":"2027-03-01T07:00:00Z","reason":""}""")]
    [TestCase("""{"from":"2027-03-01T06:00:00Z","to":"2027-03-01T07:00:00Z"}""")]
    public async Task RefusesAnInvalidClosure(string body)
    {
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");

        await ProblemAsync(
            await Client.PostAsync(new Uri("/api/closures", UriKind.Relative), content), HttpStatusCode.BadRequest);
    }
}

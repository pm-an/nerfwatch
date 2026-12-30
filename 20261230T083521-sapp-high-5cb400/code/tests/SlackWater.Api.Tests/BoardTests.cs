using System.Net;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class BoardTests : ApiTest
{
    [Test]
    public async Task The_board_holds_the_period_and_the_nearest_tides()
    {
        var waiting = await CreateCallAsync(vessel: "Waiting");
        var planned = await CreateCallAsync(vessel: "Planned");
        await PlanAsync(planned, "A", "2027-03-01T08:00:00Z");
        var cancelled = await CreateCallAsync(vessel: "Cancelled");
        await PostAsync($"/api/calls/{Id(cancelled)}/cancel", new { expectedRevision = 1 });

        var board = await GetAsync("/api/board?from=2027-03-01T07:00:00Z&to=2027-03-01T13:00:00Z");
        var later = await GetAsync("/api/board?from=2027-03-02T00:00:00Z&to=2027-03-03T00:00:00Z");

        Assert.That(Texts(board.GetProperty("calls"), "vesselName"), Is.EquivalentTo(Words("Waiting", "Planned")));
        Assert.That(Texts(later.GetProperty("calls"), "id"), Is.EqualTo(Words(Id(waiting))));
        Assert.That(
            Texts(board.GetProperty("tides"), "at"),
            Is.EqualTo(Words("2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z", "2027-03-01T18:55:00Z")));
        Assert.That(Texts(board.GetProperty("berths"), "code"), Is.EqualTo(Words("A", "B", "C")));
        Assert.That(board.GetProperty("rules")[0].GetProperty("transitMinutes").GetInt32(), Is.EqualTo(60));
    }

    [TestCase("")]
    [TestCase("?from=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-02T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-02T00:00:00Z")]
    [TestCase("?from=yesterday&to=2027-03-02T00:00:00Z")]
    public async Task A_period_must_be_complete_ordered_and_short(string query) =>
        await GetAsync($"/api/board{query}", HttpStatusCode.BadRequest);

    [Test]
    public async Task A_closure_sends_planned_calls_back_and_frees_their_place()
    {
        var call = await CreateCallAsync();
        await PlanAsync(call, "A", "2027-03-01T08:00:00Z");

        var answer = await PostAsync(
            "/api/closures",
            new { from = "2027-03-01T07:30:00Z", to = "2027-03-01T07:45:00Z", reason = "Dredging" },
            HttpStatusCode.Created);

        var affected = answer.GetProperty("affectedCalls")[0];
        Assert.That(affected.GetProperty("status").GetString(), Is.EqualTo("NeedsReplan"));
        Assert.That(affected.GetProperty("plannedBerth").GetString(), Is.EqualTo("A"));
        Assert.That(affected.GetProperty("revision").GetInt32(), Is.EqualTo(3));
        var other = await CreateCallAsync("2027-03-01T08:45:00Z");
        await PlanAsync(other, "A", "2027-03-01T08:45:00Z");
        var history = await GetAsync($"/api/calls/{Id(call)}/history");
        Assert.That(history[0].GetProperty("kind").GetString(), Is.EqualTo("ClosureAffected"));
    }

    [Test]
    public async Task A_closure_needs_an_order_and_a_reason()
    {
        await PostAsync(
            "/api/closures",
            new { from = "2027-03-01T08:00:00Z", to = "2027-03-01T08:00:00Z", reason = "Dredging" },
            HttpStatusCode.BadRequest);
        await PostAsync(
            "/api/closures",
            new { from = "2027-03-01T08:00:00Z", to = "2027-03-01T09:00:00Z", reason = new string('a', 201) },
            HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Health_answers_when_the_database_does()
    {
        var response = await Client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}

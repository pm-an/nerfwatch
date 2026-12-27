using System.Net;
using System.Net.Http.Json;

namespace SlackWater.Api.Tests;

public sealed class ClosureTests : ApiTest
{
    [Test]
    public async Task Closure_sends_ships_in_transit_back_to_planning_and_frees_their_berth()
    {
        var hit = await Api.CreatePlannedCallAsync("A", "2027-03-01T08:00:00Z");
        var alongside = await Api.CreatePlannedCallAsync("C", "2027-03-01T06:00:00Z", 600);

        var answer = await SlackWaterApi.ReadAsync(await CloseAsync("2027-03-01T10:30:00Z", "2027-03-01T10:45:00Z"), HttpStatusCode.Created);

        Assert.That((string?)answer["closure"]!["reason"], Is.EqualTo("Regatta"));
        var affected = answer["affectedCalls"]!.AsArray().Single()!;
        Assert.That((string?)affected["id"], Is.EqualTo((string?)hit["id"]));
        Assert.That((string?)affected["status"], Is.EqualTo("NeedsReplan"));
        Assert.That((string?)affected["plannedBerth"], Is.EqualTo("A"));
        Assert.That((int)affected["revision"]!, Is.EqualTo(3));
        Assert.That((string?)(await Api.GetAsync($"/api/calls/{hit["id"]}/history"))[0]!["kind"], Is.EqualTo("ClosureAffected"));
        Assert.That((await Api.GetAsync($"/api/calls/{alongside["id"]}/history")).AsArray(), Has.Count.EqualTo(2));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(5));
        Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(5));

        await Api.CreatePlannedCallAsync("A", "2027-03-01T07:30:00Z");
        var replanned = await SlackWaterApi.ReadAsync(await Api.PlanAsync(affected, "B", "2027-03-01T18:00:00Z"));
        Assert.That((string?)replanned["status"], Is.EqualTo("Planned"));
        Assert.That((string?)(await Api.GetAsync($"/api/calls/{hit["id"]}/history"))[0]!["kind"], Is.EqualTo("Replanned"));
    }

    [Test]
    public async Task Closure_must_start_before_it_ends_and_have_a_reason()
    {
        await SlackWaterApi.ReadProblemAsync(await CloseAsync("2027-03-01T10:00:00Z", "2027-03-01T10:00:00Z"), HttpStatusCode.BadRequest);
        await SlackWaterApi.ReadProblemAsync(await CloseAsync("2027-03-01T10:00:00Z", "2027-03-01T11:00:00Z", ""), HttpStatusCode.BadRequest);
        await SlackWaterApi.ReadProblemAsync(await CloseAsync("2027-03-01T10:00:00Z", "2027-03-01T11:00:00Z", new string('x', 201)), HttpStatusCode.BadRequest);
        Assert.That(await Api.CountAsync("closures"), Is.Zero);
    }

    private Task<HttpResponseMessage> CloseAsync(string from, string to, string reason = "Regatta") =>
        Api.Client.PostAsJsonAsync("/api/closures", new { from, to, reason });
}

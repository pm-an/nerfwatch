using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class ClosureTests : ApiTest
{
    private Task<HttpResponseMessage> CloseAsync(string from, string to, string reason = "Survey") =>
        Client.PostAsJsonAsync("/api/closures", new { from, to, reason });

    [Test]
    public async Task A_closure_over_a_transit_asks_for_a_new_plan_and_frees_the_slot()
    {
        var call = await PlannedAsync(await CreateAsync(), "C", "2027-03-01T06:00:00Z");

        var answer = await ReadAsync(await CloseAsync("2027-03-01T05:30:00Z", "2027-03-01T05:45:00Z"), HttpStatusCode.Created);

        var affected = answer["affectedCalls"]![0]!;
        Assert.That(Text(affected["status"]), Is.EqualTo("NeedsReplan"));
        Assert.That(Text(affected["plannedBerth"]), Is.EqualTo("C"));
        Assert.That(affected["revision"]!.GetValue<int>(), Is.EqualTo(3));
        var history = await GetAsync($"/api/calls/{Id(call)}/history");
        Assert.That(Text(history[0]!["kind"]), Is.EqualTo("ClosureAffected"));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(3));
        Assert.That(Texts((await GetAsync(Board))["closures"]!, "reason"), Is.EqualTo((string[])["Survey"]));
    }

    [Test]
    public async Task A_closure_during_the_stay_only_leaves_the_plan_alone()
    {
        await PlannedAsync(await CreateAsync(), "C", "2027-03-01T06:00:00Z");

        var answer = await ReadAsync(await CloseAsync("2027-03-01T06:00:00Z", "2027-03-01T09:00:00Z"), HttpStatusCode.Created);

        Assert.That(answer["affectedCalls"]!.AsArray(), Is.Empty);
    }

    [TestCase("2027-03-01T06:00:00Z", "2027-03-01T06:00:00Z", "Survey")]
    [TestCase("2027-03-01T06:00:00Z", "2027-03-01T07:00:00Z", "")]
    public async Task A_bad_closure_is_a_400(string from, string to, string reason) =>
        await ReadAsync(await CloseAsync(from, to, reason), HttpStatusCode.BadRequest);

    [Test]
    public async Task A_closure_over_all_time_stops_nothing_else()
    {
        await PlannedAsync(await CreateAsync(), "C", "2027-03-01T06:00:00Z");
        await CreateAsync();

        await ReadAsync(await CloseAsync("0001-01-01T00:00:00Z", "9999-12-31T23:59:59.9999999Z"), HttpStatusCode.Created);

        Assert.That((await GetAsync(Board))["calls"]!.AsArray(), Has.Count.EqualTo(2));
        Assert.That((await GetAsync("/api/day-plan"))["leftOut"]!.AsArray(), Has.Count.EqualTo(2));
    }
}

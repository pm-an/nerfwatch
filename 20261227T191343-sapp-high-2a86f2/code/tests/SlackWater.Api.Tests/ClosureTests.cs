using System.Net;

namespace SlackWater.Api.Tests;

public sealed class ClosureTests : ApiTest
{
    [Test]
    public async Task Moves_planned_calls_whose_transit_it_overlaps_to_replan_and_frees_their_berth()
    {
        var struck = await PlanAsync(await CreateAsync(Barge(stayMinutes: 240, name: "Struck")), "A", Morning);
        await PlanAsync(await CreateAsync(Barge(stayMinutes: 960, name: "Moored")), "C", "2027-03-01T03:00:00Z");

        var answer = await ReadAsync(await TryCloseAsync("2027-03-01T12:30:00Z", "2027-03-01T14:30:00Z"), HttpStatusCode.Created);

        Assert.That(Text(answer["closure"]!, "reason"), Is.EqualTo("Dredging"));
        var affected = answer["affectedCalls"]!.AsArray().Single()!;
        Assert.That(Text(affected, "id"), Is.EqualTo(Text(struck, "id")));
        Assert.That(Text(affected, "status"), Is.EqualTo("NeedsReplan"));
        Assert.That(Text(affected, "plannedBerth"), Is.EqualTo("A"));
        Assert.That(Text(affected, "plannedArrival"), Is.EqualTo(Morning));
        Assert.That(affected["revision"]!.GetValue<int>(), Is.EqualTo(3));
        await PlanAsync(await CreateAsync(Barge(stayMinutes: 120)), "A", Morning);
    }

    [Test]
    public async Task A_closed_harbour_refuses_transits()
    {
        await TryCloseAsync("2027-03-01T07:30:00Z", "2027-03-01T07:40:00Z");
        var problem = await ReadProblemAsync(await TryPlanAsync(await CreateAsync(Barge()), "A", Morning), HttpStatusCode.UnprocessableEntity);
        AssertList(Texts(problem["violations"]), "harbour.closed");
    }

    [Test]
    public async Task A_closure_for_ever_leaves_the_rest_working()
    {
        await ReadAsync(await TryCloseAsync("0001-01-01T00:00:00Z", "9999-12-31T23:59:59.9999999Z"), HttpStatusCode.Created);
        var call = await CreateAsync(Barge());
        Assert.That((await GetAsync($"/api/calls/{Text(call, "id")}/suggestion"))["slot"], Is.Null);
        Assert.That((await GetBoardAsync())["closures"]!.AsArray(), Has.Count.EqualTo(1));
        Assert.That(Texts((await GetAsync("/api/day-plan"))["leftOut"]), Is.EqualTo(new[] { Text(call, "id") }));
    }

    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T08:00:00Z", "Dredging")]
    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T09:00:00Z", "")]
    public async Task Refuses_an_invalid_closure(string from, string to, string reason) =>
        await ReadProblemAsync(await TryCloseAsync(from, to, reason), HttpStatusCode.BadRequest);

    [TestCase(200, HttpStatusCode.Created)]
    [TestCase(201, HttpStatusCode.BadRequest)]
    public async Task Limits_the_reason(int length, HttpStatusCode expected) =>
        await ReadAsync(await TryCloseAsync("2027-03-01T08:00:00Z", "2027-03-01T09:00:00Z", new string('x', length)), expected);
}

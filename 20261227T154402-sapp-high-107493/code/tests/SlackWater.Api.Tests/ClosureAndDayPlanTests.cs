using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.DayPlans;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Api.Tests;

public class ClosureAndDayPlanTests : ApiTest
{
    private static readonly string[] SwappedBerths = ["A", "B"];

    [Test]
    public async Task A_closure_sends_blocked_calls_back_and_frees_their_place()
    {
        var call = await PlannedAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");

        var added = await ReadAsync<AddClosureResponse>(
            await AddClosureAsync("2027-03-01T16:00:00Z", "2027-03-01T16:30:00Z"), HttpStatusCode.Created);

        var affected = added.AffectedCalls.Single();
        var history = await Client.GetFromJsonAsync<List<EventResponse>>($"/api/calls/{call.Id}/history", Json);
        Assert.Multiple(async () =>
        {
            Assert.That((affected.Status, affected.PlannedBerth, affected.Revision), Is.EqualTo((CallStatus.NeedsReplan, "B", 3)));
            Assert.That(history![0].Kind, Is.EqualTo(CallEventKind.ClosureAffected));
            Assert.That(await QueryAsync(db => db.Outbox.CountAsync()), Is.EqualTo(3));
        });
    }

    [Test]
    public async Task A_closure_that_touches_no_transit_affects_nothing()
    {
        await PlannedAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");

        var added = await ReadAsync<AddClosureResponse>(
            await AddClosureAsync("2027-03-01T16:45:00Z", "2027-03-01T19:45:00Z"), HttpStatusCode.Created);

        Assert.That(added.AffectedCalls, Is.Empty);
    }

    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T10:00:00Z", "Fog")]
    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T11:00:00Z", "")]
    public async Task An_invalid_closure_is_refused(string from, string to, string reason) =>
        await ProblemAsync(
            await Client.PostAsJsonAsync("/api/closures", new { from, to, reason }), HttpStatusCode.BadRequest);

    [Test]
    public async Task The_day_plan_is_only_a_proposal_until_it_is_saved()
    {
        await CreateCallAsync(NewCall("Tern"));
        await CreateCallAsync(NewCall("Skua", priority: 3));
        var never = await CreateCallAsync(NewCall("Whale", length: 400));

        var proposal = await Client.GetFromJsonAsync<DayPlanResponse>("/api/day-plan", Json);
        var eventsBefore = await QueryAsync(db => db.Events.CountAsync());
        var saved = await ReadAsync<SaveDayPlanResponse>(await SaveAsync([.. proposal!.Stays]));

        Assert.Multiple(async () =>
        {
            Assert.That(proposal.Stays, Has.Count.EqualTo(2));
            Assert.That(proposal.LeftOut, Is.EqualTo(new[] { never.Id }));
            Assert.That(proposal.Cost, Is.GreaterThan(4320));
            Assert.That(eventsBefore, Is.EqualTo(3));
            Assert.That(saved.Calls.Select(call => call.Id), Is.EqualTo(proposal.Stays.Select(stay => stay.CallId)));
            Assert.That(saved.Calls.Select(call => call.Status), Is.All.EqualTo(CallStatus.Planned));
            Assert.That(await QueryAsync(db => db.Outbox.CountAsync()), Is.EqualTo(5));
        });
    }

    [Test]
    public async Task Two_planned_calls_can_swap_places_in_one_request()
    {
        var first = await PlannedAsync(await CreateCallAsync(NewCall("Tern", draught: 4)), "B", "2027-03-01T06:00:00Z");
        var second = await PlannedAsync(await CreateCallAsync(NewCall("Skua", draught: 4)), "A", "2027-03-02T06:00:00Z");

        var saved = await ReadAsync<SaveDayPlanResponse>(await SaveAsync(
            Stay(first, "A", "2027-03-02T06:00:00Z"), Stay(second, "B", "2027-03-01T06:00:00Z")));

        Assert.That(saved.Calls.Select(call => call.PlannedBerth), Is.EqualTo(SwappedBerths));
    }

    [Test]
    public async Task A_day_plan_is_saved_whole_or_not_at_all_and_lists_each_broken_rule_once()
    {
        var first = await CreateCallAsync(NewCall("Tern"));
        var second = await CreateCallAsync(NewCall("Skua"));
        var third = await CreateCallAsync(NewCall("Gull"));

        var problem = await ProblemAsync(
            await SaveAsync(
                Stay(first, "B", "2027-03-01T16:45:00Z"),
                Stay(second, "B", "2027-03-01T16:45:00Z"),
                Stay(third, "B", "2027-03-01T12:45:00Z")),
            HttpStatusCode.UnprocessableEntity);

        Assert.Multiple(async () =>
        {
            Assert.That(Violations(problem), Is.Unique);
            Assert.That(Violations(problem), Is.SupersetOf(new[] { ViolationCodes.ChannelBusy, ViolationCodes.BerthOccupied, ViolationCodes.BerthDepth }));
            Assert.That(await QueryAsync(db => db.Calls.CountAsync(call => call.Status == CallStatus.Planned)), Is.Zero);
        });
    }

    [Test]
    public async Task A_day_plan_is_checked_for_input_then_existence_then_revision()
    {
        var call = await CreateCallAsync();
        var good = Stay(call, "B", "2027-03-01T16:45:00Z");
        var unknown = good with { CallId = Guid.NewGuid() };

        await ProblemAsync(await SaveAsync(), HttpStatusCode.BadRequest);
        await ProblemAsync(await SaveAsync(good, good), HttpStatusCode.BadRequest);
        await ProblemAsync(await SaveAsync(unknown with { Berth = "Z" }), HttpStatusCode.BadRequest);
        await ProblemAsync(await SaveAsync(good with { ExpectedRevision = 9 }, unknown), HttpStatusCode.NotFound);
        await ProblemAsync(await SaveAsync(good with { ExpectedRevision = 9 }), HttpStatusCode.Conflict);
    }

    [TestCase("""{"stays":[null]}""")]
    [TestCase("""{"stays":null}""")]
    [TestCase("""{"stays":[{}]}""")]
    [TestCase("""{}""")]
    public async Task A_day_plan_without_proper_stays_is_refused(string body)
    {
        var response = await Client.PutAsync(
            "/api/day-plan", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        await ProblemAsync(response, HttpStatusCode.BadRequest);
    }

    private Task<HttpResponseMessage> AddClosureAsync(string from, string to) =>
        Client.PostAsJsonAsync("/api/closures", new { from, to, reason = "Dredging" });

    private static DayPlanStay Stay(CallResponse call, string berth, string arrival) =>
        new(call.Id, berth, DateTimeOffset.Parse(arrival, null), call.Revision);

    private Task<HttpResponseMessage> SaveAsync(params DayPlanStay[] stays) =>
        Client.PutAsJsonAsync("/api/day-plan", new { stays });
}

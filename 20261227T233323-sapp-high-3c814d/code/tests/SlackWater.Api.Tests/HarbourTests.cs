using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;
using SlackWater.Domain;

namespace SlackWater.Api.Tests;

public class HarbourTests : ApiTest
{
    private async Task<CallResponse> PlannedAsync(DateTimeOffset requested, string berth, DateTimeOffset arrival)
    {
        var call = await CreateAsync(NewCall(requested, draught: 3));
        var response = await PlanAsync(call, berth, arrival);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), await response.Content.ReadAsStringAsync());
        return await ReadAsync<CallResponse>(response);
    }

    [Test]
    public async Task A_closure_sends_the_calls_whose_transits_it_overlaps_back_to_be_planned()
    {
        var hit = await PlannedAsync(March(1, 10), "B", March(1, 16, 45));
        var spared = await PlannedAsync(March(2, 5), "B", March(2, 5, 15));

        var response = await Client.PostAsJsonAsync("/api/closures", new { from = March(1, 16), to = March(1, 16, 30), reason = "Fog" });
        var added = await ReadAsync<AddClosureResponse>(response);

        Assert.Multiple(async () =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(added.AffectedCalls.Select(call => call.Id), Is.EqualTo(new[] { hit.Id }));
            Assert.That(added.AffectedCalls[0].Status, Is.EqualTo(CallStatus.NeedsReplan));
            Assert.That(added.AffectedCalls[0].PlannedBerth, Is.EqualTo("B"));
            var board = await BoardAsync(March(1, 0), March(3, 0));
            Assert.That(board.Closures.Single().Reason, Is.EqualTo("Fog"));
            Assert.That(board.Calls.Single(call => call.Id == spared.Id).Status, Is.EqualTo(CallStatus.Planned));
            var history = await GetAsync<List<EventResponse>>($"/api/calls/{hit.Id}/history");
            Assert.That(history[0].Kind, Is.EqualTo(CallEventKind.ClosureAffected));
        });
    }

    [Test]
    public async Task The_board_shows_planned_calls_whose_transits_reach_the_period()
    {
        var call = await PlannedAsync(March(1, 10), "B", March(1, 16, 45));

        // The visit runs from 15:45 to 20:45.
        Assert.Multiple(async () =>
        {
            Assert.That((await BoardAsync(March(1, 20, 30), March(2, 0))).Calls.Select(found => found.Id), Is.EqualTo(new[] { call.Id }));
            Assert.That((await BoardAsync(March(1, 20, 45), March(2, 0))).Calls, Is.Empty);
            Assert.That((await BoardAsync(March(1, 0), March(1, 15, 46))).Calls, Has.Count.EqualTo(1));
            Assert.That((await BoardAsync(March(1, 0), March(1, 15, 45))).Calls, Is.Empty);
        });
    }

    [TestCase("")]
    [TestCase("?from=2027-03-01T00:00:00Z")]
    [TestCase("?from=soon&to=2027-03-02T00:00:00Z")]
    [TestCase("?from=2027-03-02T00:00:00Z&to=2027-03-02T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-02T00:00:00Z")]
    public async Task A_bad_period_is_refused(string query)
    {
        await AssertProblemAsync(await Client.GetAsync("/api/board" + query), HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task The_day_plan_is_proposed_without_saving_and_saved_as_a_whole()
    {
        var first = await CreateAsync(NewCall(March(1, 10), name: "Skua"));
        var second = await CreateAsync(NewCall(March(1, 10), name: "Tern", priority: 5));
        var impossible = await CreateAsync(NewCall(March(1, 10), name: "Giant", length: 400));

        var plan = await GetAsync<DayPlanResponse>("/api/day-plan");
        var untouched = await BoardAsync(March(1, 0), March(3, 0));
        var response = await Client.PutAsJsonAsync("/api/day-plan", new { stays = plan.Stays });
        var saved = await ReadAsync<SaveDayPlanResponse>(response);

        Assert.Multiple(() =>
        {
            Assert.That(plan.Stays.Select(stay => stay.CallId), Is.EquivalentTo(new[] { first.Id, second.Id }));
            Assert.That(plan.LeftOut, Is.EqualTo(new[] { impossible.Id }));
            Assert.That(plan.Cost, Is.GreaterThan(4320));
            Assert.That(untouched.Calls.Select(call => call.Status), Is.All.EqualTo(CallStatus.Waiting));
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(saved.Calls.Select(call => call.Id), Is.EqualTo(plan.Stays.Select(stay => stay.CallId)));
            Assert.That(saved.Calls.Select(call => call.Status), Is.All.EqualTo(CallStatus.Planned));
        });
    }

    [Test]
    public async Task Two_planned_calls_can_swap_places_in_one_request()
    {
        var first = await PlannedAsync(March(1, 6), "A", March(1, 6));
        var second = await PlannedAsync(March(1, 7), "C", March(1, 7));
        object[] swapped =
        [
            new { callId = first.Id, berth = "A", arrival = March(1, 7), expectedRevision = 2 },
            new { callId = second.Id, berth = "C", arrival = March(1, 6), expectedRevision = 2 },
        ];

        var response = await Client.PutAsJsonAsync("/api/day-plan", new { stays = swapped });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), await response.Content.ReadAsStringAsync());
    }

    [Test]
    public async Task One_bad_stay_keeps_the_whole_day_plan_from_being_saved()
    {
        var good = await CreateAsync(NewCall(March(1, 10)));
        var bad = await CreateAsync(NewCall(March(1, 10)));
        object Stay(Guid id, string berth, int revision = 1) =>
            new { callId = id, berth, arrival = March(1, 16, 45), expectedRevision = revision };
        Task<HttpResponseMessage> Save(params object?[] stays) => Client.PutAsJsonAsync("/api/day-plan", new { stays });

        await AssertProblemAsync(await Save(), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await Save(null, null), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await Save(Stay(good.Id, "B"), Stay(good.Id, "A")), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await Save(Stay(good.Id, "Z")), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await Save(Stay(good.Id, "B"), Stay(Guid.NewGuid(), "A", 9)), HttpStatusCode.NotFound);
        await AssertProblemAsync(await Save(Stay(good.Id, "B"), Stay(bad.Id, "A", 9)), HttpStatusCode.Conflict);
        await AssertProblemAsync(await Save(Stay(good.Id, "B"), Stay(bad.Id, "B")), HttpStatusCode.UnprocessableEntity);
        Assert.That((await BoardAsync(March(1, 0), March(3, 0))).Calls.Select(call => call.Revision), Is.All.EqualTo(1));
    }

    [Test]
    public async Task Extreme_calls_and_closures_do_not_stop_the_others_from_being_served()
    {
        var normal = await CreateAsync(NewCall(March(1, 10)));
        await CreateAsync(NewCall(DateTimeOffset.MinValue, name: "Ancient", stayMinutes: 20160));
        await CreateAsync(NewCall(DateTimeOffset.MaxValue, name: "Distant", stayMinutes: 20160));
        await CreateAsync(NewCall(March(1, 10), name: "Vast", length: 7e27, draught: 7e27, priority: 5));
        var forever = await Client.PostAsJsonAsync(
            "/api/closures", new { from = DateTimeOffset.MinValue, to = March(1, 1), reason = "Since always" });
        var endless = await Client.PostAsJsonAsync(
            "/api/closures", new { from = March(20, 0), to = DateTimeOffset.MaxValue, reason = "For good" });

        var board = await BoardAsync(March(1, 0), March(3, 0));
        var slot = await GetAsync<SuggestionResponse>($"/api/calls/{normal.Id}/suggestion");
        var plan = await GetAsync<DayPlanResponse>("/api/day-plan");
        var far = await Client.GetAsync("/api/board?from=9999-12-30T00:00:00Z&to=9999-12-31T23:59:59.9999999Z");

        Assert.Multiple(() =>
        {
            Assert.That(forever.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(endless.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(board.Calls, Has.Count.EqualTo(4));
            Assert.That(slot.Slot, Is.Not.Null);
            Assert.That(plan.Stays.Select(stay => stay.CallId), Is.EqualTo(new[] { normal.Id }));
            Assert.That(far.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        });
    }
}

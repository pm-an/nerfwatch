using System.Net;
using System.Text;
using System.Text.Json;
using SlackWater.Application.Calls;
using SlackWater.Application.DayPlans;
using SlackWater.Domain;

namespace SlackWater.Api.Tests;

internal sealed class DayPlanTests : ApiTest
{
    private static readonly DateTimeOffset FirstSlot = new(2027, 3, 1, 16, 45, 0, TimeSpan.Zero);

    [Test]
    public async Task Proposal_CoversTheWaitingCallsAndSavesNothing()
    {
        var fits = await Api.CreateCallAsync(priority: 2);
        var neverFits = await Api.CreateCallAsync(stayMinutes: 300);
        var planned = await Api.PlanAsync(await Api.CreateCallAsync(), "B", "2027-03-01T17:45:00Z");

        var proposal = await Api.GetAsync<DayPlanResponse>("/api/day-plan");

        var stay = proposal.Stays.Single();
        Assert.Multiple(() =>
        {
            Assert.That(stay.CallId, Is.EqualTo(fits.Id));
            Assert.That(stay.ExpectedRevision, Is.EqualTo(fits.Revision));
            Assert.That(proposal.LeftOut, Is.EqualTo(new[] { neverFits.Id }));
            var waited = (int)(stay.Arrival - fits.RequestedArrival).TotalMinutes;
            Assert.That(proposal.Cost, Is.EqualTo((2 * waited) + 4320));
        });
        Assert.That((await Api.GetAsync<EventResponse[]>($"/api/calls/{fits.Id}/history")), Has.Length.EqualTo(1));
        Assert.That(planned.Status, Is.EqualTo(CallStatus.Planned));
    }

    [Test]
    public async Task Proposal_CanBeAcceptedAsItIs()
    {
        await Api.CreateCallAsync(vesselName: "Aurora");
        await Api.CreateCallAsync(vesselName: "Borealis");
        var proposal = await Api.GetAsync<DayPlanResponse>("/api/day-plan");

        var saved = await HarbourApi.ReadAsync<SaveDayPlanResponse>(await Api.PutDayPlanAsync([.. proposal.Stays]));

        Assert.That(saved.Calls.Select(call => call.Id), Is.EqualTo(proposal.Stays.Select(stay => stay.CallId)));
        Assert.That(saved.Calls.Select(call => call.Status), Is.All.EqualTo(CallStatus.Planned));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(4));
        Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(4));
    }

    [Test]
    public async Task Save_LetsTwoPlannedCallsSwapPlaces()
    {
        var first = await Api.PlanAsync(await Api.CreateCallAsync(), "B", "2027-03-01T16:45:00Z");
        var second = await Api.PlanAsync(await Api.CreateCallAsync(), "B", "2027-03-02T05:15:00Z");

        var response = await Api.PutDayPlanAsync(Stay(first, second), Stay(second, first));

        var saved = await HarbourApi.ReadAsync<SaveDayPlanResponse>(response);
        Assert.That(
            saved.Calls.Select(call => call.PlannedArrival),
            Is.EqualTo(new[] { second.PlannedArrival, first.PlannedArrival }));

        static DayPlanStay Stay(CallResponse call, CallResponse place) =>
            new(call.Id, "B", place.PlannedArrival ?? default, call.Revision);
    }

    [Test]
    public async Task Save_StoresNothingWhenOneStayBreaksARule()
    {
        var good = await Api.CreateCallAsync();
        var tooLong = await Api.CreateCallAsync(length: 100);

        var response = await Api.PutDayPlanAsync(
            new DayPlanStay(good.Id, "A", FirstSlot, 1),
            new DayPlanStay(tooLong.Id, "B", FirstSlot, 1));

        var problem = await HarbourApi.ReadProblemAsync(response, HttpStatusCode.UnprocessableEntity);
        Assert.That(
            problem.GetProperty("violations").EnumerateArray().Select(code => code.GetString()),
            Is.EquivalentTo(new[] { ViolationCodes.BerthLength, ViolationCodes.ChannelBusy }));
        Assert.That(await Api.CountAsync("ship_calls WHERE status = 'Waiting'"), Is.EqualTo(2));
    }

    [Test]
    public async Task Save_ChecksInputThenIdThenRevision()
    {
        var call = await Api.CreateCallAsync();
        var stale = new DayPlanStay(call.Id, "B", FirstSlot, 7);
        var unknown = stale with { CallId = Guid.NewGuid() };

        await ExpectAsync(HttpStatusCode.BadRequest);
        await ExpectAsync(HttpStatusCode.BadRequest, stale, stale);
        await ExpectAsync(HttpStatusCode.BadRequest, stale, unknown with { Berth = "Z" });
        await ExpectAsync(HttpStatusCode.NotFound, stale, unknown);
        await ExpectAsync(HttpStatusCode.Conflict, stale);

        async Task ExpectAsync(HttpStatusCode status, params DayPlanStay[] stays) =>
            await HarbourApi.ReadProblemAsync(await Api.PutDayPlanAsync(stays), status);
    }

    [TestCase("""{"stays":[null]}""")]
    [TestCase("""{"stays":null}""")]
    [TestCase("""{}""")]
    [TestCase("null")]
    public async Task Save_RefusesABodyWithoutStays(string body)
    {
        var response = await Api.Client.PutAsync("/api/day-plan", new StringContent(body, Encoding.UTF8, "application/json"));

        await HarbourApi.ReadProblemAsync(response, HttpStatusCode.BadRequest);
    }
}

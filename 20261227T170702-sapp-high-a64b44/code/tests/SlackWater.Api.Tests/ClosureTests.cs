using System.Net;
using SlackWater.Application.Closures;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Api.Tests;

public sealed class ClosureTests : ApiTest
{
    [Test]
    public async Task Closure_takes_the_slot_of_ships_in_transit_only()
    {
        var hit = await Api.PlanAsync(await Api.CreateCallAsync("2027-03-01T08:00Z"), "A", "2027-03-01T08:00Z");
        var spared = await Api.PlanAsync(await Api.CreateCallAsync("2027-03-01T06:30Z", 7), "C", "2027-03-01T06:30Z");
        var next = await Api.CreateCallAsync("2027-03-01T08:00Z");

        var answer = await HarbourApi.ReadAsync<AddClosureResponse>(
            await Api.TryCloseAsync("2027-03-01T07:30Z", "2027-03-01T07:40Z"), HttpStatusCode.Created);

        Assert.That(answer.Closure with { Id = Guid.Empty }, Is.EqualTo(
            new ClosureResponse(Guid.Empty, Utc("2027-03-01 07:30"), Utc("2027-03-01 07:40"), "Dredging")));
        Assert.That(answer.AffectedCalls, Is.EqualTo(new[] { hit with { Status = CallStatus.NeedsReplan, Revision = 3 } }));
        Assert.That((await Api.BoardAsync()).Calls, Does.Contain(spared));
        await Api.PlanAsync(next, "A", "2027-03-01T08:40Z");
    }

    [Test]
    public async Task Later_plans_respect_the_closure()
    {
        await Api.TryCloseAsync("2027-03-01T07:00Z", "2027-03-01T08:00Z");
        var call = await Api.CreateCallAsync("2027-03-01T08:00Z");

        var codes = await HarbourApi.ReadViolationsAsync(await Api.TryPlanAsync(call.Id, "A", "2027-03-01T08:00Z", 1));

        Assert.That(codes.Single(), Is.EqualTo(ViolationCodes.HarbourClosed));
    }

    [TestCase("2027-03-01T08:00Z", "2027-03-01T08:00Z", "Dredging")]
    [TestCase("2027-03-01T09:00Z", "2027-03-01T08:00Z", "Dredging")]
    [TestCase("2027-03-01T08:00Z", "2027-03-01T09:00Z", "")]
    [TestCase("2027-03-01T08:00Z", "2027-03-01T09:00Z", "\0")]
    public async Task Invalid_closures_are_refused(string from, string to, string reason) =>
        await HarbourApi.ReadProblemAsync(await Api.TryCloseAsync(from, to, reason), 400);

    [TestCase(200, 201)]
    [TestCase(201, 400)]
    public async Task Reasons_have_at_most_200_characters(int length, int status) =>
        Assert.That(
            (int)(await Api.TryCloseAsync("2027-03-01T08:00Z", "2027-03-01T09:00Z", new string('x', length))).StatusCode, Is.EqualTo(status));

    [Test]
    public async Task Closure_of_all_time_does_not_stop_the_board_or_the_plans()
    {
        var call = await Api.CreateCallAsync("2027-03-01T08:00Z");

        await HarbourApi.ReadAsync<AddClosureResponse>(
            await Api.TryCloseAsync("0001-01-01T00:00:00Z", "9999-12-31T23:59:59.9999999Z"), HttpStatusCode.Created);

        Assert.That((await Api.BoardAsync()).Closures, Has.Count.EqualTo(1));
        Assert.That(await Api.SuggestionAsync(call.Id), Is.Null);
        Assert.That((await Api.DayPlanAsync()).LeftOut, Is.EqualTo(new[] { call.Id }));
    }
}

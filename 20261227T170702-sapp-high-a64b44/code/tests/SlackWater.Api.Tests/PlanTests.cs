using System.Net;
using SlackWater.Application.Calls;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Api.Tests;

public sealed class PlanTests : ApiTest
{
    private const string Morning = "2027-03-01T08:00Z";

    [Test]
    public async Task Valid_plan_is_saved()
    {
        var call = await Api.CreateCallAsync(Morning);

        var planned = await Api.PlanAsync(call, "C", "2027-03-01T10:10:00+02:00");

        Assert.That(planned, Is.EqualTo(call with
        {
            Status = CallStatus.Planned, PlannedBerth = "C", PlannedArrival = Utc("2027-03-01 08:10"), Revision = 2,
        }));
        Assert.That((await Api.BoardAsync()).Calls.Single(), Is.EqualTo(planned));
    }

    [Test]
    public async Task Broken_rules_are_all_named_and_nothing_is_saved()
    {
        var call = await Api.CreateCallAsync("2027-03-01T12:00Z", draught: 7, length: 150);

        var codes = await HarbourApi.ReadViolationsAsync(await Api.TryPlanAsync(call.Id, "B", "2027-03-01T12:00Z", 1));

        Assert.That(codes, Is.EquivalentTo(new[] { ViolationCodes.BerthLength, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth }));
        Assert.That((await Api.BoardAsync()).Calls.Single(), Is.EqualTo(call));
        Assert.That(await Api.Database.CountAsync("outbox_messages"), Is.EqualTo(1));
    }

    [Test]
    public async Task Checks_go_from_input_to_call_to_revision_to_rules()
    {
        var call = await Api.CreateCallAsync(Morning);
        const string lowWater = "2027-04-01T00:00Z";

        await HarbourApi.ReadProblemAsync(await Api.TryPlanAsync(Guid.NewGuid(), "Z", lowWater, 9), 400);
        await HarbourApi.ReadProblemAsync(await Api.TryPlanAsync(call.Id, "a\0", lowWater, 9), 400);
        await HarbourApi.ReadProblemAsync(await Api.TryPlanAsync(Guid.NewGuid(), "A", lowWater, 9), 404);
        await HarbourApi.ReadProblemAsync(await Api.TryPlanAsync(call.Id, "A", lowWater, 9), 409);
        await HarbourApi.ReadProblemAsync(await Api.TryPlanAsync(call.Id, "A", lowWater, 1), 422);
    }

    [Test]
    public async Task Ship_may_move_within_its_own_slot()
    {
        var call = await Api.PlanAsync(await Api.CreateCallAsync(Morning), "A", Morning);

        var moved = await Api.PlanAsync(call, "A", "2027-03-01T08:05Z");

        Assert.That(moved.Revision, Is.EqualTo(3));
    }

    [Test]
    public async Task Requests_that_compete_for_the_channel_never_both_succeed()
    {
        var calls = new List<CallResponse>();
        for (var i = 0; i < 8; i++)
        {
            calls.Add(await Api.CreateCallAsync(Morning));
        }

        var berths = new[] { "A", "B", "C" };
        var responses = await Task.WhenAll(calls.Select((call, i) => Api.TryPlanAsync(call.Id, berths[i % berths.Length], Morning, 1)));

        Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(7));
    }

    [Test]
    public async Task Two_planners_with_the_same_revision_do_not_overwrite_each_other()
    {
        var call = await Api.CreateCallAsync(Morning);

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 6).Select(i => Api.TryPlanAsync(call.Id, "A", $"2027-03-01T08:0{i}Z", 1)));

        Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.Conflict), Is.EqualTo(5));
        Assert.That(await Api.HistoryAsync(call.Id), Has.Length.EqualTo(2));
    }
}

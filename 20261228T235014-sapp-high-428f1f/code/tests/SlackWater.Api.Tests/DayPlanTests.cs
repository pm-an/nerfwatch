using System.Net;
using System.Text.Json;

namespace SlackWater.Api.Tests;

public sealed class DayPlanTests : ApiTestBase
{
    private const string Path = "/api/day-plan";

    private static readonly string[] BrokenByTheBadStays = ["channel.depth", "channel.busy"];

    [Test]
    public async Task Without_open_calls_the_proposal_is_empty()
    {
        var proposal = await Api.GetAsync(Path);

        Assert.That(proposal.GetRawText(), Is.EqualTo("""{"stays":[],"leftOut":[],"cost":0}"""));
    }

    [Test]
    public async Task A_proposal_covers_every_open_call_and_saves_nothing()
    {
        await Api.CreateCallAsync("One");
        await Api.CreateCallAsync("Two", priority: 5);
        var tooLong = await Api.CreateCallAsync("Too long", length: 500, priority: 2);

        var proposal = await Api.GetAsync(Path);

        var stays = proposal.GetProperty("stays");
        Assert.Multiple(() =>
        {
            Assert.That(stays.GetArrayLength(), Is.EqualTo(2));
            Assert.That(stays[0].GetProperty("expectedRevision").GetInt32(), Is.EqualTo(1));
            Assert.That(proposal.GetProperty("leftOut").Joined(), Is.EqualTo(tooLong.Id()));
            Assert.That(proposal.GetProperty("cost").GetInt32(), Is.GreaterThan(2 * 4320));
        });
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(3));
    }

    [Test]
    public async Task An_accepted_proposal_is_saved_in_the_order_it_was_sent()
    {
        await Api.CreateCallAsync("One");
        await Api.CreateCallAsync("Two");
        var stays = (await Api.GetAsync(Path)).GetProperty("stays").EnumerateArray().Reverse().ToList();

        var saved = (await HarbourApi.ReadAsync(await SaveAsync([.. stays]))).GetProperty("calls");

        Assert.That(saved.Texts("id"), Is.EqualTo(stays.Select(stay => stay.Text("callId"))));
        Assert.That(saved.Texts("status"), Is.All.EqualTo("Planned"));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(4));
        Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(4));
    }

    [Test]
    public async Task Two_planned_calls_may_swap_places_in_one_request()
    {
        var first = await PlannedAsync("One", "B", "2027-03-01T16:45:00Z");
        var second = await PlannedAsync("Two", "A", "2027-03-01T17:45:00Z");

        var saved = await HarbourApi.ReadAsync(await SaveAsync(
            Stay(first, "A", "2027-03-01T17:45:00Z"), Stay(second, "B", "2027-03-01T16:45:00Z")));

        Assert.That(saved.GetProperty("calls").Joined("plannedBerth"), Is.EqualTo("A B"));
    }

    [Test]
    public async Task One_bad_stay_keeps_all_from_being_saved_and_each_code_is_named_once()
    {
        var good = await Api.CreateCallAsync("Good");
        var bad = await Api.CreateCallAsync("Bad");
        var alsoBad = await Api.CreateCallAsync("Also bad");

        var response = await SaveAsync(
            Stay(good, "B", "2027-03-01T16:45:00Z"),
            Stay(bad, "A", "2027-03-01T12:00:00Z"),
            Stay(alsoBad, "C", "2027-03-01T12:00:00Z"));

        var problem = await RefusedAsync(response, HttpStatusCode.UnprocessableEntity);
        Assert.That(problem.GetProperty("violations").Texts(), Is.EquivalentTo(BrokenByTheBadStays));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(3));
    }

    [Test]
    public async Task A_day_plan_is_checked_in_the_order_400_404_409_422()
    {
        var call = await Api.CreateCallAsync();
        var tooShallow = Stay(call, "B", "2027-03-01T12:00:00Z");
        var stale = new { callId = call.Id(), berth = "B", arrival = "2027-03-01T12:00:00Z", expectedRevision = 9 };
        var unknown = new { callId = Guid.NewGuid(), berth = "B", arrival = "2027-03-01T12:00:00Z", expectedRevision = 1 };
        var noBerth = new { callId = Guid.NewGuid(), berth = "Z", arrival = "2027-03-01T12:00:00Z", expectedRevision = 1 };

        await RefusedAsync(await SaveAsync(), HttpStatusCode.BadRequest);
        await RefusedAsync(await SaveAsync(tooShallow, tooShallow), HttpStatusCode.BadRequest);
        await RefusedAsync(await SaveAsync(stale, unknown, noBerth), HttpStatusCode.BadRequest);
        await RefusedAsync(await SaveAsync(stale, unknown), HttpStatusCode.NotFound);
        await RefusedAsync(await SaveAsync(stale), HttpStatusCode.Conflict);
        await RefusedAsync(await SaveAsync(tooShallow), HttpStatusCode.UnprocessableEntity);
    }

    private static object Stay(JsonElement call, string berth, string arrival) =>
        new { callId = call.Id(), berth, arrival, expectedRevision = call.Revision() };

    private async Task<JsonElement> PlannedAsync(string vesselName, string berth, string arrival)
    {
        var call = await Api.CreateCallAsync(vesselName, stayMinutes: 120);
        return await HarbourApi.ReadAsync(await Api.PlanAsync(call, berth, arrival));
    }

    private Task<HttpResponseMessage> SaveAsync(params object[] stays) =>
        Api.SendAsync(HttpMethod.Put, Path, new { stays });
}

using System.Text.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class DayPlanTests : ApiFixture
{
    [Test]
    public async Task An_empty_harbour_gets_an_empty_proposal()
    {
        var proposal = await Api.GetAsync("/api/day-plan");

        Assert.Multiple(() =>
        {
            Assert.That(proposal.GetProperty("stays").GetArrayLength(), Is.Zero);
            Assert.That(proposal.GetProperty("leftOut").GetArrayLength(), Is.Zero);
            Assert.That(proposal.GetProperty("cost").GetInt32(), Is.Zero);
        });
    }

    [Test]
    public async Task A_proposal_places_what_fits_names_the_rest_and_saves_nothing()
    {
        var fits = await Api.CreateCallAsync(arrival: "2027-03-01T10:00:00Z", draught: 6.4, priority: 2);
        var tooLong = await Api.CreateCallAsync("Leviathan", length: 400, priority: 3);

        var proposal = await Api.GetAsync("/api/day-plan");

        var stay = proposal.GetProperty("stays").EnumerateArray().Single();
        Assert.Multiple(() =>
        {
            Assert.That(stay.Text("callId"), Is.EqualTo(fits.Id()));
            Assert.That(stay.Text("arrival"), Is.EqualTo("2027-03-01T16:45:00Z"));
            Assert.That(stay.GetProperty("expectedRevision").GetInt32(), Is.EqualTo(1));
            Assert.That(proposal.GetProperty("leftOut").Texts(), Is.EqualTo(new[] { tooLong.Id() }));
            Assert.That(proposal.GetProperty("cost").GetInt32(), Is.EqualTo((2 * 405) + (3 * 4320)));
        });
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(2));
    }

    [Test]
    public async Task A_proposal_is_accepted_as_a_whole_in_the_order_sent()
    {
        for (var index = 0; index < 4; index++)
        {
            await Api.CreateCallAsync($"Ship {index}");
        }

        var stays = (await Api.GetAsync("/api/day-plan")).GetProperty("stays").EnumerateArray().Reverse().ToArray();
        var saved = (await (await Api.SaveDayPlanAsync([.. stays.Cast<object>()])).ReadAsync(200)).GetProperty("calls");

        Assert.Multiple(() =>
        {
            Assert.That(stays, Has.Length.EqualTo(4));
            Assert.That(saved.Texts("id"), Is.EqualTo(stays.Select(stay => stay.Text("callId"))));
            Assert.That(saved.Texts("status"), Has.All.EqualTo("Planned"));
        });
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(8));
        Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(8));
    }

    [Test]
    public async Task Two_planned_calls_may_swap_places()
    {
        var first = await (await Api.PlanAsync(await Api.CreateCallAsync("Aurora"), "A", "2027-03-01T08:00:00Z")).ReadAsync(200);
        var second = await (await Api.PlanAsync(await Api.CreateCallAsync("Borealis"), "C", "2027-03-01T09:00:00Z")).ReadAsync(200);

        var response = await Api.SaveDayPlanAsync(
            Stay(first, "C", "2027-03-01T09:00:00Z"), Stay(second, "A", "2027-03-01T08:00:00Z"));

        Assert.That((await response.ReadAsync(200)).GetProperty("calls").Texts("plannedBerth"), Is.EqualTo((string[])["C", "A"]));
    }

    [Test]
    public async Task One_broken_stay_saves_none_and_each_code_is_listed_once()
    {
        var first = await Api.CreateCallAsync("Aurora");
        var second = await Api.CreateCallAsync("Borealis");
        var third = await Api.CreateCallAsync("Corona");

        var response = await Api.SaveDayPlanAsync(
            Stay(first, "A", "2027-03-01T08:00:00Z"), Stay(second, "A", "2027-03-01T08:00:00Z"), Stay(third, "C", "2027-03-01T10:00:00Z"));

        var violations = (await response.ReadAsync(422)).GetProperty("violations").Texts();
        Assert.That(violations, Is.EquivalentTo((string[])["berth.occupied", "channel.busy"]));
        Assert.That((await Api.GetBoardAsync()).GetProperty("calls").Texts("status"), Has.All.EqualTo("Waiting"));
    }

    [Test]
    public async Task Checks_come_in_the_order_input_call_revision_rules()
    {
        var call = await Api.CreateCallAsync();
        var unknown = JsonDocument.Parse($$"""{ "id": "{{Guid.NewGuid()}}" }""").RootElement;
        const string low = "2027-03-01T08:00:00Z";

        await (await Api.SaveDayPlanAsync()).ReadAsync(400);
        await (await Api.SaveDayPlanAsync(Stay(call, "A", low), Stay(call, "B", low))).ReadAsync(400);
        await (await Api.SaveDayPlanAsync(Stay(call, "A", low), Stay(unknown, "X", low))).ReadAsync(400);
        await (await Api.SaveDayPlanAsync(Stay(call, "A", low, 9), Stay(unknown, "B", low))).ReadAsync(404);
        await (await Api.SaveDayPlanAsync(Stay(call, "A", "2030-03-01T08:00:00Z", 9))).ReadAsync(409);
        await (await Api.SaveDayPlanAsync(Stay(call, "A", "2030-03-01T08:00:00Z"))).ReadAsync(422);
    }

    private static object Stay(JsonElement call, string berth, string arrival, int? revision = null) => new
    {
        callId = call.Id(),
        berth,
        arrival,
        expectedRevision = revision ?? (call.TryGetProperty("revision", out var current) ? current.GetInt32() : 1),
    };
}

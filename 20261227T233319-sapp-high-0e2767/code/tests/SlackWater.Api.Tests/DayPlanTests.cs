using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SlackWater.Api.Tests;

public sealed class DayPlanTests : ApiTests
{
    [Test]
    public async Task A_harbour_without_waiting_ships_has_an_empty_plan()
    {
        await PlanAsync(await CreateSmallAsync("2027-03-01T06:00:00Z"), "B", "2027-03-01T06:00:00Z");

        Assert.That((await GetAsync("/api/day-plan")).GetRawText(), Is.EqualTo("""{"stays":[],"leftOut":[],"cost":0}"""));
    }

    [Test]
    public async Task The_proposal_covers_all_waiting_ships_and_saves_nothing()
    {
        var early = await CreateAsync(NewCall("2027-03-01T10:00:00Z", name: "Aurora", priority: 2));
        var never = await CreateAsync(NewCall("2027-03-01T10:00:00Z", stayMinutes: 300, name: "Borealis", priority: 3));

        var plan = await GetAsync("/api/day-plan");

        var stay = plan.GetProperty("stays").EnumerateArray().Single();
        Assert.That(stay.GetRawText(), Is.EqualTo(
            $$"""{"callId":"{{IdOf(early)}}","berth":"B","arrival":"2027-03-01T16:45:00Z","expectedRevision":1}"""));
        Assert.That(plan.GetProperty("leftOut").EnumerateArray().Single().GetString(), Is.EqualTo(IdOf(never)));
        Assert.That(plan.GetProperty("cost").GetInt32(), Is.EqualTo((2 * 405) + (3 * 4320)));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(2));
    }

    [Test]
    public async Task An_accepted_proposal_is_saved_as_a_whole()
    {
        for (var index = 0; index < 4; index++)
        {
            await CreateSmallAsync("2027-03-01T06:00:00Z", $"Tern {index}");
        }

        var stays = (await GetAsync("/api/day-plan")).GetProperty("stays");
        var saved = (await ReadAsync(await PutAsync(stays), HttpStatusCode.OK)).GetProperty("calls").EnumerateArray().ToList();

        Assert.That(saved.Select(IdOf), Is.EqualTo(stays.EnumerateArray().Select(stay => Text(stay, "callId"))));
        Assert.That(saved.Select(call => Text(call, "status")), Is.All.EqualTo("Planned"));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(8));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(8));
    }

    [Test]
    public async Task Two_planned_ships_can_swap_places()
    {
        var first = await PlanAsync(await CreateSmallAsync("2027-03-01T06:00:00Z"), "B", "2027-03-01T06:00:00Z");
        var second = await PlanAsync(await CreateSmallAsync("2027-03-01T06:00:00Z"), "B", "2027-03-01T10:00:00Z");

        var answer = await PutAsync(new[] { Stay(first, "B", "2027-03-01T10:00:00Z"), Stay(second, "B", "2027-03-01T06:00:00Z") });

        await ReadAsync(answer, HttpStatusCode.OK);
        Assert.That(await GetKindsAsync(first), Does.StartWith("Replanned"));
    }

    [Test]
    public async Task One_broken_stay_keeps_all_of_them_from_being_saved()
    {
        var good = await CreateSmallAsync("2027-03-01T06:00:00Z");
        var close = await CreateSmallAsync("2027-03-01T06:00:00Z");
        var deep = await CreateAsync(NewCall("2027-03-01T12:00:00Z"));

        var answer = await PutAsync(new[]
        {
            Stay(good, "B", "2027-03-01T06:00:00Z"),
            Stay(close, "B", "2027-03-01T06:30:00Z"),
            Stay(deep, "A", "2027-03-01T13:00:00Z"),
        });

        Assert.That(await ReadViolationsAsync(answer), Is.EqualTo("berth.occupied, channel.busy, channel.depth"));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(3));
    }

    [Test]
    public async Task Checks_run_from_input_to_id_to_revision_to_rules()
    {
        var call = await CreateAsync(NewCall("2027-03-01T12:00:00Z"));
        var shallow = Stay(call, "B", "2027-03-01T12:00:00Z");
        var stale = new { callId = IdOf(call), berth = "B", arrival = "2027-03-01T12:00:00Z", expectedRevision = 2 };
        var unknown = new { callId = Guid.NewGuid(), berth = "B", arrival = "2027-03-01T12:00:00Z", expectedRevision = 1 };
        var invalid = new { callId = Guid.NewGuid(), berth = "Q", arrival = "2027-03-01T12:00:00Z", expectedRevision = 1 };

        await ReadProblemAsync(await PutAsync(new object[] { shallow, stale }), HttpStatusCode.BadRequest);
        await ReadProblemAsync(await PutAsync(new object[] { stale, unknown, invalid }), HttpStatusCode.BadRequest);
        await ReadProblemAsync(await PutAsync(new object[] { stale, unknown }), HttpStatusCode.NotFound);
        await ReadProblemAsync(await PutAsync(new object[] { stale }), HttpStatusCode.Conflict);
        await ReadProblemAsync(await PutAsync(new object[] { shallow }), HttpStatusCode.UnprocessableEntity);
    }

    [TestCase("""{"stays":[]}""")]
    [TestCase("""{"stays":null}""")]
    [TestCase("""{"stays":[null]}""")]
    [TestCase("""{}""")]
    [TestCase("null")]
    public async Task A_plan_without_stays_is_refused(string body)
    {
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");

        await ReadProblemAsync(await Client.PutAsync("/api/day-plan", content), HttpStatusCode.BadRequest);
    }

    private Task<HttpResponseMessage> PutAsync(object stays) => Client.PutAsJsonAsync("/api/day-plan", new { stays });

    private static object Stay(JsonElement call, string berth, string arrival) =>
        new { callId = IdOf(call), berth, arrival, expectedRevision = call.GetProperty("revision").GetInt32() };
}

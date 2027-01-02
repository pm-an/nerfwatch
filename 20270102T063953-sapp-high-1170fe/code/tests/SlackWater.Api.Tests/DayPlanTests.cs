using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class DayPlanTests : ApiTest
{
    [Test]
    public async Task Proposes_places_for_all_open_calls_and_saves_nothing()
    {
        var early = await CreateCallAsync("Early", draught: 6.4);
        var late = await CreateCallAsync("Late", requestedArrival: "2027-03-02T10:00:00Z", priority: 2);
        var impossible = await CreateCallAsync("Impossible", length: 900, priority: 3);

        var plan = await GetAsync("/api/day-plan");

        Assert.That(Texts(plan["stays"], "callId"), Is.EqualTo($"{early["id"]}, {late["id"]}"));
        Assert.That((string?)plan["stays"]![0]!["berth"], Is.EqualTo("B"));
        Assert.That((string?)plan["stays"]![0]!["arrival"], Is.EqualTo("2027-03-01T16:45:00Z"));
        Assert.That((int?)plan["stays"]![0]!["expectedRevision"], Is.EqualTo(1));
        Assert.That(Texts(plan["leftOut"]), Is.EqualTo($"{impossible["id"]}"));
        Assert.That((int?)plan["cost"], Is.EqualTo(405 + (3 * 4320)));
        Assert.That(await CountAsync("calls WHERE status = 'Waiting'"), Is.EqualTo(3));
    }

    [Test]
    public async Task Proposes_nothing_without_open_calls()
    {
        var plan = await GetAsync("/api/day-plan");

        Assert.That(plan["stays"]!.AsArray(), Is.Empty);
        Assert.That(plan["leftOut"]!.AsArray(), Is.Empty);
        Assert.That((int?)plan["cost"], Is.Zero);
    }

    [Test]
    public async Task Saves_its_own_proposal_with_an_event_and_a_message_for_each_call()
    {
        for (var index = 0; index < 5; index++)
        {
            await CreateCallAsync($"Ship {index}", draught: 5);
        }

        var proposal = await GetAsync("/api/day-plan");
        using var response = await SaveAsync([.. proposal["stays"]!.AsArray().Select(stay => stay!)]);
        var saved = (await ReadAsync(response))["calls"];

        Assert.That(Texts(saved, "id"), Is.EqualTo(Texts(proposal["stays"], "callId")));
        Assert.That(saved!.AsArray().Select(call => (string?)call!["status"]), Is.All.EqualTo("Planned"));
        Assert.That(await CountAsync("call_events WHERE kind = 'Planned'"), Is.EqualTo(5));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(10));
    }

    [Test]
    public async Task Lets_two_planned_ships_swap_places()
    {
        var first = await PlanSuccessfullyAsync(await CreateCallAsync("First"), "A", "2027-03-01T10:00:00Z");
        var second = await PlanSuccessfullyAsync(await CreateCallAsync("Second"), "B", "2027-03-01T15:00:00Z");

        using var response = await SaveAsync(Stay(first, "B", "2027-03-01T15:00:00Z"), Stay(second, "A", "2027-03-01T10:00:00Z"));
        var saved = (await ReadAsync(response))["calls"];

        Assert.That(Texts(saved, "vesselName"), Is.EqualTo("First, Second"));
        Assert.That(Texts(saved, "plannedBerth"), Is.EqualTo("B, A"));
    }

    [Test]
    public async Task Saves_none_when_one_stay_breaks_a_rule_and_names_every_code_once()
    {
        var good = await CreateCallAsync("Good");
        var tooLong = await CreateCallAsync("Too long", length: 100);
        var alsoTooLong = await CreateCallAsync("Also too long", length: 110);

        using var response = await SaveAsync(
            Stay(good, "A", "2027-03-01T10:00:00Z"),
            Stay(tooLong, "B", "2027-03-02T10:00:00Z"),
            Stay(alsoTooLong, "B", "2027-03-02T10:00:00Z"));

        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "berth.length", "berth.occupied", "channel.busy");
        Assert.That(await CountAsync("calls WHERE status = 'Waiting'"), Is.EqualTo(3));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(3));
    }

    [Test]
    public async Task Saves_arrivals_outside_the_steps_and_the_48_hours()
    {
        var call = await CreateCallAsync(requestedArrival: "2027-02-01T10:00:00Z");

        using var response = await SaveAsync(Stay(call, "B", "2027-03-01T16:43:21Z"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Checks_in_the_order_400_404_409_422()
    {
        var call = await CreateCallAsync(length: 900);
        var unknown = new JsonObject { ["id"] = Guid.NewGuid(), ["revision"] = 1 };
        var stale = new JsonObject { ["id"] = call["id"]!.DeepClone(), ["revision"] = 7 };

        using var unknownBerth = await SaveAsync(Stay(unknown, "Z", "2027-03-01T10:00:00Z"));
        using var unknownCall = await SaveAsync(Stay(stale, "A", "2027-03-01T10:00:00Z"), Stay(unknown, "A", "2027-03-01T10:00:00Z"));
        using var old = await SaveAsync(Stay(stale, "A", "2027-03-01T10:00:00Z"));
        using var broken = await SaveAsync(Stay(call, "A", "2027-03-01T10:00:00Z"));

        await AssertProblemAsync(unknownBerth, HttpStatusCode.BadRequest);
        await AssertProblemAsync(unknownCall, HttpStatusCode.NotFound);
        await AssertProblemAsync(old, HttpStatusCode.Conflict);
        await AssertProblemAsync(broken, HttpStatusCode.UnprocessableEntity, "berth.length");
    }

    [Test]
    public async Task Refuses_an_empty_plan_a_missing_stay_and_the_same_call_twice()
    {
        var call = await CreateCallAsync();

        using var empty = await SaveAsync();
        using var missing = await Client.PutAsJsonAsync("/api/day-plan", new { stays = new object?[] { null } });
        using var twice = await SaveAsync(Stay(call, "A", "2027-03-01T10:00:00Z"), Stay(call, "B", "2027-03-02T10:00:00Z"));

        await AssertProblemAsync(empty, HttpStatusCode.BadRequest);
        await AssertProblemAsync(missing, HttpStatusCode.BadRequest);
        await AssertProblemAsync(twice, HttpStatusCode.BadRequest);
    }

    private static JsonObject Stay(JsonNode call, string berth, string arrival) => new()
    {
        ["callId"] = call["id"]!.DeepClone(),
        ["berth"] = berth,
        ["arrival"] = arrival,
        ["expectedRevision"] = call["revision"]!.DeepClone(),
    };

    private Task<HttpResponseMessage> SaveAsync(params JsonNode[] stays) =>
        Client.PutAsJsonAsync("/api/day-plan", new { stays });
}

using System.Text.Json.Nodes;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class DayPlanTests : ApiTest
{
    [Test]
    public async Task A_proposal_saves_nothing_until_it_is_accepted_as_a_whole()
    {
        await CreateCallAsync("One", priority: 5);
        await CreateCallAsync("Two");
        await CreateCallAsync("Too deep", draught: 20);

        var proposal = await ReadAsync("/api/day-plan");
        var untouched = await ScalarAsync("SELECT count(*) FROM calls WHERE \"Status\" = 'Waiting'");
        using var accepted = await SendAsync(HttpMethod.Put, "/api/day-plan", new { stays = proposal["stays"] });
        var saved = (await BodyAsync(accepted))["calls"]!.AsArray();

        Assert.Multiple(() =>
        {
            Assert.That(untouched, Is.EqualTo(3));
            Assert.That(proposal["stays"]!.AsArray(), Has.Count.EqualTo(2));
            Assert.That(proposal["leftOut"]!.AsArray(), Has.Count.EqualTo(1));
            Assert.That((int)proposal["cost"]!, Is.GreaterThanOrEqualTo(4320));
            Assert.That((int)accepted.StatusCode, Is.EqualTo(200));
            Assert.That(
                saved.Select(call => (string)call!["id"]!),
                Is.EqualTo(proposal["stays"]!.AsArray().Select(stay => (string)stay!["callId"]!)));
        });
        Assert.That(await ScalarAsync("SELECT count(*) FROM outbox_messages"), Is.EqualTo(5));
    }

    [Test]
    public async Task One_broken_stay_saves_none()
    {
        var good = await CreateCallAsync("Good");
        var bad = await CreateCallAsync("Bad");

        using var response = await SendAsync(HttpMethod.Put, "/api/day-plan", new
        {
            stays = new[] { Stay(good, "B", "2027-03-01T16:45:00Z"), Stay(bad, "B", "2027-03-01T16:45:00Z") },
        });
        var problem = await BodyAsync(response);

        Assert.Multiple(() =>
        {
            Assert.That((int)response.StatusCode, Is.EqualTo(422));
            Assert.That(
                problem["violations"]!.AsArray().Select(code => (string)code!),
                Is.EquivalentTo((string[])["berth.occupied", "channel.busy"]));
        });
        Assert.That(await ScalarAsync("SELECT count(*) FROM calls WHERE \"Status\" = 'Planned'"), Is.Zero);
    }

    [Test]
    public async Task Two_planned_calls_can_swap_places_in_one_request()
    {
        var first = await CreateCallAsync("First");
        var second = await CreateCallAsync("Second");
        using var one = await PlanAsync(first, "B", "2027-03-01T16:45:00Z");
        using var two = await PlanAsync(second, "A", "2027-03-02T05:15:00Z");
        Assert.That(new[] { (int)one.StatusCode, (int)two.StatusCode }, Is.EqualTo((int[])[200, 200]));

        using var swapped = await SendAsync(HttpMethod.Put, "/api/day-plan", new
        {
            stays = new[] { Stay(first, "A", "2027-03-02T05:15:00Z", 2), Stay(second, "B", "2027-03-01T16:45:00Z", 2) },
        });

        Assert.That((int)swapped.StatusCode, Is.EqualTo(200), await swapped.Content.ReadAsStringAsync());
    }

    [Test]
    public async Task A_day_plan_is_refused_for_bad_input_unknown_calls_and_old_revisions()
    {
        var call = await CreateCallAsync();
        var stay = Stay(call, "B", "2027-03-01T16:45:00Z");
        var unknown = Stay(JsonNode.Parse($$"""{"id":"{{Guid.NewGuid()}}"}""")!, "B", "2027-03-01T16:45:00Z");
        object[] bodies =
        [
            new { stays = Array.Empty<object>() },
            new { stays = new[] { stay, stay } },
            new { stays = new object?[] { null } },
            new { stays = new[] { stay, unknown } },
            new { stays = new[] { Stay(call, "B", "2027-03-01T16:45:00Z", 9) } },
        ];

        var statuses = new List<int>();
        foreach (var body in bodies)
        {
            using var response = await SendAsync(HttpMethod.Put, "/api/day-plan", body);
            statuses.Add((int)response.StatusCode);
        }

        Assert.That(statuses, Is.EqualTo((int[])[400, 400, 400, 404, 409]));
    }

    private static object Stay(JsonNode call, string berth, string arrival, int expectedRevision = 1) =>
        new { callId = Id(call), berth, arrival, expectedRevision };
}

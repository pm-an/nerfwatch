using System.Net;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiTest
{
    [Test]
    public async Task A_new_call_waits_with_priority_one_and_utc_times()
    {
        var call = await PostAsync(
            "/api/calls",
            new
            {
                vesselName = "Morning Tern",
                length = 80,
                draught = 4.5,
                needsShorePower = true,
                requestedArrival = "2027-03-01T10:00:00+02:00",
                stayMinutes = 180,
            },
            HttpStatusCode.Created);

        Assert.Multiple(() =>
        {
            Assert.That(call.GetProperty("status").GetString(), Is.EqualTo("Waiting"));
            Assert.That(call.GetProperty("priority").GetInt32(), Is.EqualTo(1));
            Assert.That(call.GetProperty("revision").GetInt32(), Is.EqualTo(1));
            Assert.That(call.GetProperty("requestedArrival").GetString(), Is.EqualTo("2027-03-01T08:00:00Z"));
            Assert.That(call.GetProperty("plannedBerth").ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.Null));
        });
        Assert.That(await CountAsync("call_events"), Is.EqualTo(1));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(1));
    }

    [TestCase("2027-03-01T10:00:00Z", 180, "B", "2027-03-01T16:45:00Z")]
    [TestCase("2027-03-01T10:00:00Z", 300, null, null)]
    [TestCase("2027-03-01T08:00:00Z", 540, "A", "2027-03-01T08:00:00Z")]
    public async Task The_seeded_harbour_gives_the_suggestions_of_the_examples(
        string requested, int stay, string? berth, string? arrival)
    {
        var call = await CreateCallAsync(requested, stay);

        var slot = (await GetAsync($"/api/calls/{Id(call)}/suggestion")).GetProperty("slot");

        if (berth is null)
        {
            Assert.That(slot.ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.Null));
        }
        else
        {
            Assert.That(slot.GetProperty("berth").GetString(), Is.EqualTo(berth));
            Assert.That(slot.GetProperty("arrival").GetString(), Is.EqualTo(arrival));
        }
    }

    [Test]
    public async Task Planning_saves_the_stay_and_its_history()
    {
        var call = await CreateCallAsync();

        var planned = await PlanAsync(call, "A", "2027-03-01T08:00:00Z");
        var moved = await PlanAsync(call, "C", "2027-03-01T08:00:00Z", revision: 2);

        Assert.That(planned.GetProperty("status").GetString(), Is.EqualTo("Planned"));
        Assert.That(moved.GetProperty("plannedBerth").GetString(), Is.EqualTo("C"));
        Assert.That(moved.GetProperty("revision").GetInt32(), Is.EqualTo(3));
        var history = await GetAsync($"/api/calls/{Id(call)}/history");
        Assert.That(Texts(history, "kind"), Is.EqualTo(Words("Replanned", "Planned", "Created")));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(3));
    }

    [Test]
    public async Task A_plan_that_breaks_rules_names_them_and_changes_nothing()
    {
        var call = await CreateCallAsync();

        var problem = await PlanAsync(call, "B", "2027-03-01T12:00:00Z", expected: HttpStatusCode.UnprocessableEntity);

        var violations = problem.GetProperty("violations").EnumerateArray().Select(code => code.GetString());
        Assert.That(violations, Is.EquivalentTo(Words("channel.depth", "berth.depth")));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(1));
    }

    [Test]
    public async Task Input_is_checked_before_the_id_the_revision_and_the_rules()
    {
        var call = await CreateCallAsync();
        var unknown = $"/api/calls/{Guid.NewGuid()}/plan";

        await PutAsync(unknown, new { berth = "Z", arrival = "2027-03-01T08:00:00Z", expectedRevision = 1 }, HttpStatusCode.BadRequest);
        await PutAsync(unknown, new { berth = "A", arrival = "2027-03-01T08:00:00Z", expectedRevision = 1 }, HttpStatusCode.NotFound);
        await PlanAsync(call, "B", "2027-03-01T12:00:00Z", revision: 7, expected: HttpStatusCode.Conflict);
    }

    [Test]
    public async Task A_cancelled_call_cannot_be_planned_or_cancelled_again()
    {
        var call = await CreateCallAsync();
        var cancel = $"/api/calls/{Id(call)}/cancel";

        await PostAsync(cancel, new { expectedRevision = 2 }, HttpStatusCode.Conflict);
        var cancelled = await PostAsync(cancel, new { expectedRevision = 1 });
        await PostAsync(cancel, new { expectedRevision = 2 }, HttpStatusCode.Conflict);
        await PlanAsync(call, "A", "2027-03-01T08:00:00Z", revision: 2, expected: HttpStatusCode.Conflict);

        Assert.That(cancelled.GetProperty("status").GetString(), Is.EqualTo("Cancelled"));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(2));
    }

    [Test]
    public async Task Ships_competing_for_the_same_berth_never_both_get_it()
    {
        var calls = new List<System.Text.Json.JsonElement>();
        for (var index = 0; index < 8; index++)
        {
            calls.Add(await CreateCallAsync());
        }

        var answers = await Task.WhenAll(calls.Select(call => Client.SendAsync(new HttpRequestMessage(
            HttpMethod.Put, $"/api/calls/{Id(call)}/plan")
        {
            Content = System.Net.Http.Json.JsonContent.Create(
                new { berth = "A", arrival = "2027-03-01T08:00:00Z", expectedRevision = 1 }),
        })));

        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(7));
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class DayPlanTests : ApiTest
{
    [Test]
    public async Task ProposesWithoutSavingAndSavesTheProposal()
    {
        var urgent = await CreateCallAsync(NewCall("Urgent", priority: 5));
        await CreateCallAsync(NewCall("Patient"));
        var hopeless = await CreateCallAsync(NewCall("Hopeless", length: 500));

        var proposal = await GetAsync("/api/day-plan");

        Assert.Multiple(() =>
        {
            Assert.That(proposal.GetProperty("stays").GetArrayLength(), Is.EqualTo(2));
            Assert.That(Strings(proposal.GetProperty("leftOut")), Is.EqualTo(Texts(Id(hopeless))));
            Assert.That(proposal.GetProperty("cost").GetInt32(), Is.GreaterThanOrEqualTo(4320));
        });
        Assert.That(await CountAsync("call_events"), Is.EqualTo(3));

        var saved = await ReadAsync(await Client.PutAsJsonAsync("/api/day-plan", new { stays = proposal.GetProperty("stays") }));

        Assert.That(Strings(saved.GetProperty("calls"), "status"), Is.EqualTo(Texts("Planned", "Planned")));
        Assert.That(Strings(saved.GetProperty("calls"), "id"), Does.Contain(Id(urgent)));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(5));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(5));
    }

    [Test]
    public async Task LetsTwoCallsSwapPlacesInOneRequest()
    {
        var first = await CreateCallAsync(NewCall("First"));
        var second = await CreateCallAsync(NewCall("Second"));
        await ReadAsync(await PlanAsync(first, "A", "2027-03-01T06:00:00Z"));
        await ReadAsync(await PlanAsync(second, "C", "2027-03-01T07:00:00Z"));

        var saved = await SaveAsync(
            Stay(first, "C", "2027-03-01T07:00:00Z", 2), Stay(second, "A", "2027-03-01T06:00:00Z", 2));

        var calls = (await ReadAsync(saved)).GetProperty("calls");
        Assert.That(Strings(calls, "plannedBerth"), Is.EqualTo(Texts("C", "A")));
    }

    [Test]
    public async Task SavesNoStayWhenOneBreaksARule()
    {
        var first = await CreateCallAsync(NewCall("First"));
        var second = await CreateCallAsync(NewCall("Second"));

        var response = await SaveAsync(
            Stay(first, "A", "2027-03-01T06:00:00Z", 1), Stay(second, "A", "2027-03-01T06:00:00Z", 1));

        var problem = await ProblemAsync(response, HttpStatusCode.UnprocessableEntity);
        Assert.That(
            Strings(problem.GetProperty("violations")),
            Is.EquivalentTo(Texts("berth.occupied", "channel.busy")));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(2));
    }

    [Test]
    public async Task ChecksUnknownCallsBeforeOldRevisions()
    {
        var call = await CreateCallAsync();
        var stale = Stay(call, "A", "2027-03-01T06:00:00Z", 7);
        var unknown = new { callId = Guid.NewGuid(), berth = "A", arrival = "2027-03-01T06:00:00Z", expectedRevision = 1 };

        await ProblemAsync(await SaveAsync(stale, unknown), HttpStatusCode.NotFound);
        await ProblemAsync(await SaveAsync(stale), HttpStatusCode.Conflict);
        await ProblemAsync(await SaveAsync(stale, stale), HttpStatusCode.BadRequest);
        await ProblemAsync(await SaveAsync(), HttpStatusCode.BadRequest);
        await ProblemAsync(await SaveAsync([null!]), HttpStatusCode.BadRequest);
    }

    private static object Stay(JsonElement call, string berth, string arrival, int revision) =>
        new { callId = Id(call), berth, arrival, expectedRevision = revision };

    private Task<HttpResponseMessage> SaveAsync(params object[] stays) =>
        Client.PutAsJsonAsync("/api/day-plan", new { stays });
}

using System.Net;
using System.Text.Json;
using SlackWater.Application.Calls;
using SlackWater.Domain;

namespace SlackWater.Api.Tests;

internal sealed class PlanTests : ApiTest
{
    private const string FirstSlot = "2027-03-01T16:45:00Z";

    [Test]
    public async Task Plan_SavesTheStay()
    {
        var call = await Api.CreateCallAsync();

        var planned = await Api.PlanAsync(call, "B", "2027-03-01T17:45:00+01:00");

        var expected = call with
        {
            Status = CallStatus.Planned,
            PlannedBerth = "B",
            PlannedArrival = DateTimeOffset.Parse(FirstSlot, null),
            Revision = 2,
        };
        Assert.That(planned, Is.EqualTo(expected));
    }

    [Test]
    public async Task Plan_NamesEveryBrokenRuleAndChangesNothing()
    {
        var other = await Api.CreateCallAsync(vesselName: "Borealis");
        await Api.PlanAsync(other, "B", FirstSlot);
        var call = await Api.CreateCallAsync(length: 100);

        var problem = await HarbourApi.ReadProblemAsync(
            await Api.PutPlanAsync(call, "B", "2027-03-01T16:00:00Z"),
            HttpStatusCode.UnprocessableEntity);

        string[] expected =
        [
            ViolationCodes.BerthLength,
            ViolationCodes.ChannelDepth,
            ViolationCodes.BerthOccupied,
            ViolationCodes.ChannelBusy,
        ];
        Assert.That(Violations(problem), Is.EqualTo(expected));
        var history = await Api.GetAsync<EventResponse[]>($"/api/calls/{call.Id}/history");
        Assert.That(history, Has.Length.EqualTo(1));
    }

    [Test]
    public async Task Plan_ChecksInputThenIdThenRevisionThenRules()
    {
        var call = await Api.CreateCallAsync();
        const string TooEarly = "2027-03-01T12:00:00Z";
        var stale = call with { Revision = 7 };

        await ExpectAsync(stale with { Id = Guid.NewGuid() }, "Z", HttpStatusCode.BadRequest);
        await ExpectAsync(stale with { Id = Guid.NewGuid() }, "B", HttpStatusCode.NotFound);
        await ExpectAsync(stale, "B", HttpStatusCode.Conflict);
        await ExpectAsync(call, "B", HttpStatusCode.UnprocessableEntity);

        async Task ExpectAsync(CallResponse target, string berth, HttpStatusCode status) =>
            await HarbourApi.ReadProblemAsync(await Api.PutPlanAsync(target, berth, TooEarly), status);
    }

    [Test]
    public async Task Plan_IsNotInConflictWithItsOwnEarlierStay()
    {
        var call = await Api.PlanAsync(await Api.CreateCallAsync(), "B", FirstSlot);

        var moved = await Api.PlanAsync(call, "B", "2027-03-01T17:00:00Z");

        Assert.That(moved.Revision, Is.EqualTo(3));
    }

    [Test]
    public async Task CompetingPlans_NeverBothSucceed()
    {
        List<CallResponse> calls = [];
        for (var number = 0; number < 6; number++)
        {
            calls.Add(await Api.CreateCallAsync(vesselName: $"Ship {number}"));
        }

        // Half of them want the same berth, all of them the same channel time.
        var answers = await Task.WhenAll(calls.Select((call, number) => Api.PutPlanAsync(call, number % 2 == 0 ? "A" : "B", FirstSlot)));

        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(5));
    }

    [Test]
    public async Task CompetingChangesOfOneCall_NeverBothSucceed()
    {
        var call = await Api.CreateCallAsync();

        var answers = await Task.WhenAll(
            Api.PutPlanAsync(call, "A", FirstSlot),
            Api.PutPlanAsync(call, "B", FirstSlot),
            Api.CancelAsync(call));

        Assert.That(
            answers.Select(answer => answer.StatusCode),
            Is.EquivalentTo(new[] { HttpStatusCode.OK, HttpStatusCode.Conflict, HttpStatusCode.Conflict }));
    }

    private static string?[] Violations(JsonElement problem) =>
        [.. problem.GetProperty("violations").EnumerateArray().Select(code => code.GetString())];
}

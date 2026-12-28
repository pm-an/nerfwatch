using System.Net;
using System.Net.Http.Json;

namespace SlackWater.Api.Tests;

/// <summary>What the API accepts must never stop it from serving the others.</summary>
public sealed class UnusualInputTests : ApiTests
{
    [Test]
    public async Task Extreme_calls_do_not_stop_the_board_a_suggestion_or_the_day_plan()
    {
        string[] extremes =
        [
            await IdOfNewAsync("0002-01-01T00:00:00Z", 20160, 1e28),
            await IdOfNewAsync("9998-12-30T00:00:00Z", 20160, 1e28),
            await IdOfNewAsync("2027-03-01T06:00:00.0000011Z", 30, 0.0001),
        ];
        var ordinary = await CreateSmallAsync("2027-03-01T06:00:00Z");

        await GetAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z");
        foreach (var id in extremes)
        {
            await GetAsync($"/api/calls/{id}/suggestion");
        }

        var plan = await GetAsync("/api/day-plan");
        Assert.That(plan.GetProperty("stays").EnumerateArray().Select(stay => Text(stay, "callId")), Has.Member(IdOf(ordinary)));
        Assert.That(plan.GetProperty("leftOut").EnumerateArray().Select(id => id.GetString()), Is.EquivalentTo(extremes[..2]));
    }

    [TestCase("0002-01-01T00:00:00Z")]
    [TestCase("9998-12-30T00:00:00Z")]
    public async Task A_plan_far_outside_the_tide_table_is_refused_like_any_other(string arrival)
    {
        var call = await CreateSmallAsync(arrival, stayMinutes: 20160);

        Assert.That(await ReadViolationsAsync(await PutPlanAsync(call, "B", arrival)), Is.EqualTo("tide.unknown"));
    }

    [TestCase("0001-01-01T00:00:00Z")]
    [TestCase("9999-12-31T23:59:59Z")]
    public async Task A_plan_at_the_end_of_time_is_invalid(string arrival)
    {
        var call = await CreateSmallAsync("2027-03-01T06:00:00Z");

        await ReadProblemAsync(await PutPlanAsync(call, "B", arrival), HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task A_body_that_is_too_large_is_refused()
    {
        var answer = await Client.PostAsJsonAsync("/api/calls", NewCall("2027-03-01T06:00:00Z", name: new string('x', 1_000_000)));

        await ReadProblemAsync(answer, HttpStatusCode.BadRequest);
    }

    private async Task<string> IdOfNewAsync(string requestedArrival, int stayMinutes, double size) => IdOf(await CreateAsync(new
    {
        vesselName = "Extreme",
        length = size,
        draught = size,
        needsShorePower = false,
        requestedArrival,
        stayMinutes,
        priority = 5,
    }));
}

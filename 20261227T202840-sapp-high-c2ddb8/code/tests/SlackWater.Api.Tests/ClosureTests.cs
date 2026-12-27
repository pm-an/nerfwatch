using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

internal sealed class ClosureTests : ApiTest
{
    [TestCase("2027-03-01T07:59:00Z", "2027-03-01T09:00:00Z", true, Description = "Touches the way in")]
    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T11:00:00Z", false, Description = "Only touches the stay")]
    [TestCase("2027-03-01T11:59:00Z", "2027-03-01T15:00:00Z", true, Description = "Touches the way out")]
    [TestCase("2027-03-01T12:00:00Z", "2027-03-01T15:00:00Z", false, Description = "Starts when the ship is gone")]
    public async Task A_closure_takes_the_plan_of_ships_in_the_channel(string from, string to, bool affected)
    {
        var call = await PlannedAsync("A", Morning, NewCall());

        var answer = await ReadAsync(await CloseAsync(from, to), HttpStatusCode.Created);

        var shown = await OnBoardAsync(call);
        Assert.That(answer["affectedCalls"]!.AsArray(), Has.Count.EqualTo(affected ? 1 : 0));
        Assert.That((string)answer["closure"]!["reason"]!, Is.EqualTo("Dredging"));
        Assert.That((string)shown["status"]!, Is.EqualTo(affected ? "NeedsReplan" : "Planned"));
        Assert.That((string)shown["plannedArrival"]!, Is.EqualTo(Morning));
    }

    [Test]
    public async Task A_call_that_lost_its_plan_no_longer_blocks_others()
    {
        await PlannedAsync("A", Morning, NewCall());
        await ReadAsync(await CloseAsync("2027-03-01T07:00:00Z", "2027-03-01T07:10:00Z"), HttpStatusCode.Created);

        await PlannedAsync("A", "2027-03-01T08:10:00Z", NewCall());
    }

    [Test]
    public async Task No_ship_passes_during_a_closure()
    {
        await ReadAsync(await CloseAsync("2027-03-01T07:00:00Z", "2027-03-01T07:10:00Z"), HttpStatusCode.Created);

        var problem = await ReadAsync(await PutPlanAsync(await CreateAsync(NewCall()), "A", Morning), HttpStatusCode.UnprocessableEntity);

        Assert.That(Violations(problem).Single(), Is.EqualTo("harbour.closed"));
    }

    [Test]
    public async Task A_wrong_closure_is_invalid()
    {
        await ReadAsync(await CloseAsync(Morning, Morning), HttpStatusCode.BadRequest);
        await ReadAsync(await CloseAsync(Morning, Evening, string.Empty), HttpStatusCode.BadRequest);
        await ReadAsync(await CloseAsync(Morning, Evening, new string('a', 201)), HttpStatusCode.BadRequest);

        Assert.That((await BoardAsync())["closures"]!.AsArray(), Is.Empty);
    }

    private Task<HttpResponseMessage> CloseAsync(string from, string to, string reason = "Dredging") =>
        Client.PostAsJsonAsync("/api/closures", new JsonObject { ["from"] = from, ["to"] = to, ["reason"] = reason });
}

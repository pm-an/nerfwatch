using System.Net;

namespace SlackWater.Api.Tests;

public sealed class PlanCallTests : ApiTest
{
    [Test]
    public async Task Saves_a_plan_that_keeps_every_rule()
    {
        var planned = await PlanAsync(await CreateAsync(Barge()), "A", "2027-03-01T09:00:00+01:00");
        Assert.That(Text(planned, "status"), Is.EqualTo("Planned"));
        Assert.That(Text(planned, "plannedBerth"), Is.EqualTo("A"));
        Assert.That(Text(planned, "plannedArrival"), Is.EqualTo(Morning));
        Assert.That(planned["revision"]!.GetValue<int>(), Is.EqualTo(2));
    }

    [Test]
    public async Task Refuses_a_plan_with_all_the_rules_it_breaks_and_changes_nothing()
    {
        await PlanAsync(await CreateAsync(Barge()), "A", Morning);
        var late = await CreateAsync(Barge());
        var problem = await ReadProblemAsync(await TryPlanAsync(late, "A", "2027-03-01T08:30:00Z"), HttpStatusCode.UnprocessableEntity);
        AssertList(Texts(problem["violations"]), "channel.busy", "berth.occupied");
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(3));
        await PlanAsync(late, "C", "2027-03-01T09:00:00Z");
    }

    [Test]
    public async Task Moves_a_ship_without_a_conflict_with_its_own_earlier_plan()
    {
        var planned = await PlanAsync(await CreateAsync(Barge()), "A", Morning);
        await PlanAsync(planned, "A", "2027-03-01T08:30:00Z");
    }

    [Test]
    public async Task Refuses_an_old_revision_before_it_looks_at_the_rules()
    {
        var call = await CreateAsync(Barge());
        await PlanAsync(call, "A", Morning);
        await ReadProblemAsync(await TryPlanAsync(call, "A", "2030-01-01T00:00:00Z"), HttpStatusCode.Conflict);
    }

    [TestCase("a")]
    [TestCase("\0")]
    public async Task Refuses_an_unknown_berth_before_it_looks_for_the_call(string berth)
    {
        var call = await CreateAsync(Barge());
        call["id"] = Guid.NewGuid().ToString();
        await ReadProblemAsync(await TryPlanAsync(call, berth, Morning), HttpStatusCode.BadRequest);
    }

    [TestCase("9999-12-31T23:59:59.9999999Z")]
    [TestCase("0001-01-01T00:00:00Z")]
    public async Task Survives_the_ends_of_time(string arrival)
    {
        var call = await CreateAsync(Barge(arrival));
        var problem = await ReadProblemAsync(await TryPlanAsync(call, "A", arrival), HttpStatusCode.UnprocessableEntity);
        AssertList(Texts(problem["violations"]), "tide.unknown");
        Assert.That((await GetAsync($"/api/calls/{Text(call, "id")}/suggestion"))["slot"], Is.Null);
        Assert.That((await GetBoardAsync())["calls"]!.AsArray(), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Only_one_of_many_requests_gets_the_same_berth()
    {
        var calls = new[] { await CreateAsync(Barge()), await CreateAsync(Barge()), await CreateAsync(Barge()), await CreateAsync(Barge()) };
        var answers = await Task.WhenAll(calls.Select(call => TryPlanAsync(call, "A", Morning)));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(3));
    }

    [Test]
    public async Task Only_one_of_many_requests_changes_the_same_revision()
    {
        var call = await CreateAsync(Barge());
        var answers = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => TryPlanAsync(call, "A", Morning)));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.Conflict), Is.EqualTo(3));
    }
}

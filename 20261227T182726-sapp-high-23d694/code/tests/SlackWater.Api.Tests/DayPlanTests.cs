namespace SlackWater.Api.Tests;

public sealed class DayPlanTests : HarbourFixture
{
    [Test]
    public async Task An_empty_harbour_has_an_empty_proposal() =>
        Assert.That((await GetAsync("/api/day-plan")).ToJsonString(), Is.EqualTo("""{"stays":[],"leftOut":[],"cost":0}"""));

    [Test]
    public async Task A_proposal_places_every_open_call_it_can_and_saves_nothing()
    {
        var first = await CreateCallAsync();
        var second = await CreateCallAsync();
        var tooLong = await CreateCallAsync(NewCall(length: 500));

        var proposal = await GetAsync("/api/day-plan");

        Assert.That(Texts(proposal["stays"]!, "callId"), Is.EquivalentTo(new[] { first, second }));
        Assert.That(Texts(proposal["stays"]!, "arrival"), Is.EqualTo(new[] { "2027-03-01T10:00:00Z", "2027-03-01T11:00:00Z" }));
        Assert.That(Texts(proposal["leftOut"]!), Is.EqualTo(new[] { tooLong }));
        Assert.That(proposal["cost"]!.GetValue<int>(), Is.EqualTo(60 + 4320));
        Assert.That(await HistoryAsync(first), Is.EqualTo(new[] { "Created" }));
    }

    [Test]
    public async Task A_proposal_can_be_accepted_as_it_is()
    {
        await PlanAsync(await CreateCallAsync(), "A", "2027-03-01T10:00:00Z");
        var ids = new[] { await CreateCallAsync(), await CreateCallAsync() };
        var proposal = await GetAsync("/api/day-plan");
        proposal.AsObject().Remove("leftOut");
        proposal.AsObject().Remove("cost");

        var saved = await SendForAsync(HttpStatusCode.OK, HttpMethod.Put, "/api/day-plan", proposal);

        Assert.That(Texts(saved["calls"]!, "id"), Is.EqualTo(Texts(proposal["stays"]!, "callId")).And.EquivalentTo(ids));
        Assert.That(Texts(saved["calls"]!, "status"), Is.All.EqualTo("Planned"));
        Assert.That(await HistoryAsync(ids[0]), Is.EqualTo(new[] { "Planned", "Created" }));
    }

    [Test]
    public async Task Two_planned_calls_may_swap_places()
    {
        var (first, second) = (await CreateCallAsync(), await CreateCallAsync());
        await PlanAsync(first, "A", "2027-03-01T10:00:00Z");
        await PlanAsync(second, "C", "2027-03-01T11:00:00Z");

        await SendForAsync(HttpStatusCode.OK, HttpMethod.Put, "/api/day-plan", NewDayPlan(
            NewStay(first, "C", "2027-03-01T11:00:00Z", 2), NewStay(second, "A", "2027-03-01T10:00:00Z", 2)));

        Assert.That(await HistoryAsync(second), Is.EqualTo(new[] { "Replanned", "Planned", "Created" }));
    }

    [Test]
    public async Task One_bad_stay_stops_them_all_and_every_broken_rule_is_named_once()
    {
        var (first, second, third) = (await CreateCallAsync(), await CreateCallAsync(), await CreateCallAsync(NewCall(length: 100)));

        var problem = await SendForAsync(HttpStatusCode.UnprocessableEntity, HttpMethod.Put, "/api/day-plan", NewDayPlan(
            NewStay(first, "A", "2027-03-01T10:00:00Z"),
            NewStay(second, "A", "2027-03-01T10:00:00Z"),
            NewStay(third, "B", "2027-03-02T10:00:00Z")));

        Assert.That(Texts(problem["violations"]!), Is.EquivalentTo(new[] { "berth.occupied", "channel.busy", "berth.length" }));
        Assert.That(await HistoryAsync(first), Is.EqualTo(new[] { "Created" }));
    }

    [Test]
    public async Task Input_is_judged_before_the_calls_their_revisions_and_the_rules()
    {
        var id = await CreateCallAsync(NewCall(length: 500));
        var known = NewStay(id, "A", "2027-03-01T10:00:00Z", 9);
        var unknown = NewStay(Guid.NewGuid().ToString(), "A", "2027-03-01T10:00:00Z");

        await SendForAsync(HttpStatusCode.BadRequest, HttpMethod.Put, "/api/day-plan", NewDayPlan());
        await SendForAsync(HttpStatusCode.BadRequest, HttpMethod.Put, "/api/day-plan", NewDayPlan(Copy(known), Copy(known)));
        await SendForAsync(
            HttpStatusCode.BadRequest, HttpMethod.Put, "/api/day-plan", NewDayPlan(Copy(unknown), NewStay(id, "Z", "2027-03-01T10:00:00Z")));
        await SendForAsync(HttpStatusCode.NotFound, HttpMethod.Put, "/api/day-plan", NewDayPlan(Copy(known), Copy(unknown)));
        await SendForAsync(HttpStatusCode.Conflict, HttpMethod.Put, "/api/day-plan", NewDayPlan(Copy(known)));
    }

    [Test]
    public async Task A_null_stay_is_refused()
    {
        var plan = NewDayPlan();
        plan["stays"]!.AsArray().Add(null);

        await SendForAsync(HttpStatusCode.BadRequest, HttpMethod.Put, "/api/day-plan", plan);
    }

    private static System.Text.Json.Nodes.JsonObject Copy(System.Text.Json.Nodes.JsonObject stay) => stay.DeepClone().AsObject();
}

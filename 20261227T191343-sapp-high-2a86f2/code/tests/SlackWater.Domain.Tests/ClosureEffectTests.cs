using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class ClosureEffectTests
{
    [TestCase("2027-03-01 11:59", "2027-03-01 12:30", true)]
    [TestCase("2027-03-01 08:00", "2027-03-01 12:00", false)]
    [TestCase("2027-03-01 06:00", "2027-03-01 07:01", true)]
    [TestCase("2027-03-01 13:00", "2027-03-01 14:00", false)]
    public void Affects_a_stay_only_when_it_overlaps_a_transit(string from, string to, bool isAffected)
    {
        var stay = Stay(Barge("2027-03-01 08:00", 4), "A", "2027-03-01 08:00");
        var affected = ClosureEffect.AffectedStays(new Closure(At(from), At(to), "Dredging"), [Rules], [stay]);
        Assert.That(affected.Any(), Is.EqualTo(isAffected));
    }
}

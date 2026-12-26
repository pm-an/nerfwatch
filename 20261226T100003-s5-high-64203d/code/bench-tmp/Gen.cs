using SlackWater.Domain;
static class Gen
{
    public static readonly DateTimeOffset T0 = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);
    public static (HarbourState, List<DayCall>) Make(int seed)
    {
        var r = new Random(seed * 7919 + 13);
        int tight = seed % 3;
        double U(double a, double b) => a + r.NextDouble() * (b - a);
        DateTimeOffset Five(double minutes) => T0.AddMinutes(Math.Round(minutes / 5) * 5);
        int nb = r.Next(3, 7), nc = r.Next(18, 41);
        var berths = new List<Berth>();
        for (int i = 0; i < nb; i++) berths.Add(new Berth(((char)('A' + i)).ToString(), 90 + 10 * r.Next(0, 13), (decimal)Math.Round(U(5, 9.5), 1), r.Next(2) == 0));
        berths[^1] = berths[^1] with { Length = 200, Depth = 9.0m, HasShorePower = true };
        var tides = new List<TidePoint>(); bool high = r.Next(2) == 0;
        for (double t = -1500 + r.Next(300); t < 60 * 24 * 8; t += r.Next(365, 381)) { tides.Add(new TidePoint(T0.AddMinutes(Math.Floor(t / 5) * 5), (decimal)Math.Round(high ? U(3.8, 4.7) : U(0.5, 1.1), 1))); high = !high; }
        TimeSpan tr() => TimeSpan.FromMinutes(tight == 2 ? 60 : tight == 1 ? 5 * r.Next(6, 13) : 5 * r.Next(3, 8));
        var rules = new List<HarbourRules> { new(T0.AddDays(-60), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), tr()) };
        if (r.Next(3) == 0) rules.Add(new(Five(U(600, 2800)), (decimal)Math.Round(U(4.6, 5.3), 1), 1.0m + 0.1m * r.Next(0, 4), 0.3m + 0.1m * r.Next(0, 3), TimeSpan.FromMinutes(15 * r.Next(1, 5)), tr()));
        var closures = new List<Closure>();
        for (int i = r.Next(0, 4); i > 0; i--) { var f = Five(U(0, 4000)); closures.Add(new(f, f.AddMinutes(5 * r.Next(12, 72)), "x")); }
        Visit V()
        {
            var len = 50 + r.Next(0, 90); if (r.Next(5) == 0) len += 40;
            var dr = Math.Round(U(3.5, tight == 2 ? 6.6 : 7.6), 1);
            return new Visit(new Guid(r.Next(), 0, 0, new byte[8]), len, (decimal)dr, r.Next(4) == 0, seed % 5 == 4 ? T0.AddMinutes(r.Next(0, 2880)) : Five(U(0, 2880)), TimeSpan.FromMinutes(15 * r.Next(8, 49)));
        }
        var st = new HarbourState(berths, tides, rules, closures, []);
        var vp = new VisitPlanner();
        for (int i = r.Next(0, 6); i > 0; i--) { var v = V(); if (vp.Suggest(st, v) is { } s) st = st with { PlannedStays = [.. st.PlannedStays, new PlannedStay(v.CallId, s.BerthCode, s.Arrival, v.Stay)] }; }
        return (st, Enumerable.Range(0, nc).Select(_ => new DayCall(V(), r.Next(1, 6))).ToList());
    }
    public static long Cost(HarbourState st, List<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var vp = new VisitPlanner(); var full = st with { PlannedStays = [.. st.PlannedStays, .. plan] };
        long cost = 0; int seen = 0;
        foreach (var c in calls)
        {
            var p = plan.SingleOrDefault(s => s.CallId == c.Visit.CallId);
            if (p is null) { cost += 4320 * c.Priority; continue; }
            seen++;
            var d = (p.Arrival - c.Visit.RequestedArrival).TotalMinutes;
            if (d < 0 || d > 2880 || d % 5 != 0 || p.Stay != c.Visit.Stay) throw new Exception("bad");
            var x = vp.Check(full, c.Visit, p.BerthCode, p.Arrival); if (x.Count > 0) throw new Exception(string.Join(",", x));
            cost += (long)d * c.Priority;
        }
        if (seen != plan.Count) throw new Exception("extra");
        return cost;
    }
    public static long Baseline(HarbourState st, List<DayCall> calls)
    {
        var vp = new VisitPlanner(); long cost = 0;
        foreach (var c in calls.OrderBy(c => c.Visit.RequestedArrival))
        {
            if (vp.Suggest(st, c.Visit) is { } s) { cost += (long)(s.Arrival - c.Visit.RequestedArrival).TotalMinutes * c.Priority; st = st with { PlannedStays = [.. st.PlannedStays, new PlannedStay(c.Visit.CallId, s.BerthCode, s.Arrival, c.Visit.Stay)] }; }
            else cost += 4320 * c.Priority;
        }
        return cost;
    }
}

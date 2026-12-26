using SlackWater.Domain;
static class Gen
{
    public static (HarbourState, List<DayCall>) Make(int seed, bool offGrid = false)
    {
        var r = new Random(1000 + seed);
        var t0 = new DateTimeOffset(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);
        var tides = new List<TidePoint>(); var t = t0.AddHours(-20).AddMinutes(r.Next(300)); var high = r.Next(2) == 0;
        var range = 0.4 * r.NextDouble();
        while (t < t0.AddHours(150)) { tides.Add(new(t, Math.Round((decimal)(high ? 4.0 + range + r.NextDouble() * .4 : 0.6 + r.NextDouble() * .4), 1))); high = !high; t = t.AddMinutes(365 + r.Next(4) * 5); }
        int nb = 3 + r.Next(4);
        var berths = new List<Berth>();
        for (int i = 0; i < nb; i++) berths.Add(new(((char)('A' + i)).ToString(), i == 0 ? 180 : 90 + 10 * r.Next(10), i == 0 ? 9.0m : 5.0m + 0.5m * r.Next(9), i == 0 || r.Next(2) == 0));
        var rules = new List<HarbourRules> { new(t0.AddDays(-60), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(r.Next(3) switch { 0 => 60, 1 => 45, _ => 30 })) };
        if (r.Next(3) == 0) rules.Add(new(t0.AddHours(12 + r.Next(48)), 5.0m - 0.1m * r.Next(4), 1.0m + 0.1m * r.Next(3), 0.3m + 0.1m * r.Next(2), TimeSpan.FromMinutes(30 + 15 * r.Next(3)), TimeSpan.FromMinutes(30 + 15 * r.Next(4))));
        var closures = new List<Closure>();
        for (int i = r.Next(4); i > 0; i--) { var f = t0.AddMinutes(15 * r.Next(4 * 80)); closures.Add(new(f, f.AddMinutes(30 * (2 + r.Next(8))), "x")); }
        var state = new HarbourState(berths, tides, rules, closures, []);
        var vp = new VisitPlanner();
        Visit V(int spread) => new(new Guid(r.Next(), 1, 2, 3, 4, 5, 6, 7, 8, 9, 10), 50 + r.Next(r.Next(3) == 0 ? 110 : 60), Math.Round(3.5m + (decimal)(r.NextDouble() * 4.0), 1), r.Next(4) == 0,
            t0.AddMinutes(offGrid ? r.Next(spread * 60) : 5 * r.Next(spread * 12)), TimeSpan.FromMinutes(offGrid ? 120 + r.Next(600) : 120 + 30 * r.Next(21)));
        for (int i = 2 + r.Next(5); i > 0; i--) { var v = V(60); if (vp.Suggest(state, v) is { } s) state = state with { PlannedStays = [.. state.PlannedStays, new(v.CallId, s.BerthCode, s.Arrival, v.Stay)] }; }
        var calls = new List<DayCall>();
        int n = 18 + r.Next(23);
        for (int i = 0; i < n; i++) calls.Add(new(V(48), 1 + r.Next(5)));
        return (state, calls);
    }
    public static double Cost(HarbourState st, List<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var vp = new VisitPlanner(); var all = st with { PlannedStays = [.. st.PlannedStays, .. plan] };
        if (plan.Select(p => p.CallId).Distinct().Count() != plan.Count) throw new("dup");
        double c = 0;
        foreach (var d in calls)
        {
            var p = plan.SingleOrDefault(x => x.CallId == d.Visit.CallId);
            if (p is null) { c += d.Priority * 4320; continue; }
            var delay = p.Arrival - d.Visit.RequestedArrival;
            if (p.Stay != d.Visit.Stay || delay < TimeSpan.Zero || delay > TimeSpan.FromHours(48) || delay.Ticks % TimeSpan.FromMinutes(5).Ticks != 0) throw new("shape");
            var v = vp.Check(all, d.Visit, p.BerthCode, p.Arrival); if (v.Count > 0) throw new(string.Join(",", v));
            c += d.Priority * delay.TotalMinutes;
        }
        return c;
    }
    public static double Naive(HarbourState st, List<DayCall> calls)
    {
        var vp = new VisitPlanner(); var s = st; var plan = new List<PlannedStay>();
        foreach (var d in calls.OrderBy(c => c.Visit.RequestedArrival)) if (vp.Suggest(s, d.Visit) is { } x) { var p = new PlannedStay(d.Visit.CallId, x.BerthCode, x.Arrival, d.Visit.Stay); plan.Add(p); s = s with { PlannedStays = [.. s.PlannedStays, p] }; }
        return Cost(st, calls, plan);
    }
}

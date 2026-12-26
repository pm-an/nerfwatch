p='/private/tmp/slackwater/runs/20261226T100003-s5-high-64203d/work/src/SlackWater.Domain/PlanSearch.cs'
s=open(p).read()
s=s.replace("Force = 0.3;","Force = 0.3, Retry2 = 0.3; public static int Pick = 1, Early = 1;")
s=s.replace("""        int s = _random.Next(_n), current""","""        int s = _random.Next(_n);
        for (int i = 1; i < Knobs.Pick; i++) { int o = _random.Next(_n); if (CostOf(o) > CostOf(s)) s = o; }
        int current""")
s=s.replace("int t = _random.Next(current), w","int t = _random.Next(current); for (int i = 1; i < Knobs.Early; i++) t = Math.Min(t, _random.Next(current)); int w")
s=s.replace("else if (sc < 0) key = _random.NextDouble() < Knobs.Retry ","else if (sc < 0) key = _random.NextDouble() < Knobs.Retry2 ")
open(p,'w').write(s)

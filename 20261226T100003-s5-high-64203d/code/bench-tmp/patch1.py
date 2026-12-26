p='/private/tmp/slackwater/runs/20261226T100003-s5-high-64203d/work/src/SlackWater.Domain/PlanSearch.cs'
s=open(p).read()
a=s.index("        var blocked = _blocked;\n        int B"); b=s.index("        _work += n + 20;")
s=s[:a]+s[b:]
s=s.replace("""        int baseO = useBase * W;
""","""        var blocked = _blocked;
        int B = _b, baseO = call * B * W;
        bool ready = false;
        var openAny = _openAny;
""")
s=s.replace("_work += n + 20;","_work += _n + 20;")
s=s.replace("if (taken == ulong.MaxValue) continue;","""if ((openAny[call * W + w] & ~taken) == 0) continue;
            if (!ready) { BlockBerths(call, v, Math.Max(from, w << 6), to); ready = true; }""")
s=s.replace("    private void Place(","""    private void BlockBerths(int call, int v, int from, int to)
    {
        var problem = _problem;
        var blocked = _blocked;
        int B = _b, n = _n;
        Array.Clear(blocked);
        var bf = problem.BerthFirst; var bl = problem.BerthLast; var stepOf = _stepOf; var berthOf = _berthOf; var variantOf = _variantOf; var usable = _usable;
        int rowBase = v * _vc, useBase = call * B;
        for (int p = 0; p < n; p++)
        {
            int sp = stepOf[p];
            if (sp < 0) continue;
            int row = rowBase + variantOf[p];
            int first = bf[row] + sp;
            if (first > to) continue;
            int last = bl[row] + sp;
            if (last < from) continue;
            int berth = berthOf[p];
            if (!usable[useBase + berth]) continue;
            if (first < from) first = from;
            if (last > to) last = to;
            StepMask.Add(blocked, berth * W, first, last);
        }
    }

    private void Place(""",1)
s=s.replace("    private readonly bool[] _usable;","    private readonly bool[] _usable;\n    private readonly ulong[] _openAny;")
s=s.replace("        _floor = new int[_n];","        _openAny = new ulong[_n * W];\n        for (int i = 0; i < problem.OpenSteps.Length; i++) _openAny[i / (_b * W) * W + i % W] |= problem.OpenSteps[i];\n        _floor = new int[_n];")
open(p,'w').write(s)

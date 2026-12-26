using System.Diagnostics; using System.Globalization; using System.Reflection; using SlackWater.Domain;
// args: q|time firstHarbour count "K=v K=v" "K=v" ...   (each quoted group is one configuration; static fields of PlanSearch)
int first = int.Parse(args[1]), N = int.Parse(args[2]); bool off = args[0].EndsWith("off");
var file = "best" + (off ? "-off" : "") + ".txt";
var best = File.Exists(file) ? File.ReadAllLines(file).Select(l => l.Split(' ')).ToDictionary(x => int.Parse(x[0]), x => (B: double.Parse(x[1]), N: double.Parse(x[2]))) : new();
var configs = args.Skip(3).ToArray(); var all = new List<(string, double[], double, double)>();
var harbours = Enumerable.Range(first, N).Select(i => Gen.Make(i, off)).ToArray();
foreach (var cfg in configs)
{
    foreach (var pair in cfg.Split(' ', StringSplitOptions.RemoveEmptyEntries))
    {
        var kv = pair.Split('='); var f = (typeof(MoveSelector).GetField(kv[0], (BindingFlags)56) ?? typeof(PlanSearch).GetField(kv[0], BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) ?? typeof(DaySchedule).GetField(kv[0], BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))!;
        f.SetValue(null, Convert.ChangeType(kv[1], f.FieldType, CultureInfo.InvariantCulture));
    }
    var res = new double[N]; double max = 0; var cpu0 = Process.GetCurrentProcess().TotalProcessorTime;
    Parallel.For(0, N, new ParallelOptions { MaxDegreeOfParallelism = args[0].StartsWith("time") ? 1 : 7 }, i =>
    {
        var (st, calls) = harbours[i]; var c0 = Process.GetCurrentProcess().TotalProcessorTime; var p = new DayPlanner().Plan(st, calls);
        if (args[0].StartsWith("time")) max = Math.Max(max, (Process.GetCurrentProcess().TotalProcessorTime - c0).TotalSeconds);
        if (args[0].StartsWith("time")) Console.WriteLine($"  {first + i} n {calls.Count} berths {st.Berths.Count} cpu {(Process.GetCurrentProcess().TotalProcessorTime - c0).TotalSeconds:F2}");
        res[i] = Gen.Cost(st, calls, p);
    });
    var cpu = (Process.GetCurrentProcess().TotalProcessorTime - cpu0).TotalSeconds / N;
    for (int i = 0; i < N; i++) best[first + i] = best.TryGetValue(first + i, out var b) ? (Math.Min(b.B, res[i]), b.N) : (res[i], Gen.Naive(harbours[i].Item1, harbours[i].Item2));
    all.Add((cfg, res, cpu, max));
}
File.WriteAllLines(file, best.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value.B} {x.Value.N}"));
foreach (var (cfg, res, cpu, max) in all)
{
    var s = Enumerable.Range(0, N).Select(i => (best[first + i].N - res[i]) / Math.Max(1e-9, best[first + i].N - best[first + i].B)).ToArray();
    if (args[0] == "qv") Console.WriteLine(string.Join("  ", s.Select((x, i) => (x, i)).OrderBy(t => t.x).Take(14).Select(t => $"{first + t.i}:{t.x:F3}/n{harbours[t.i].Item2.Count}")));
    Console.WriteLine($"mean {s.Average():F4} min {s.Min():F3} hit {s.Count(x => x >= 1)}/{N} cpu {cpu:F2} max {max:F2} | {cfg}");
}

using SlackWater.Domain;
using System.Diagnostics;
// args: count work(M) seeds [K=V...]; shard from SH/OF
int count = int.Parse(args[0]); PlanSearch.WorkLimit = (long)(double.Parse(args[1]) * 1e6); int seeds = int.Parse(args[2]);
foreach (var a in args.Skip(3)) { var kv = a.Split('='); var f = typeof(PlanSearch).GetField(kv[0])!; f.SetValue(null, Convert.ChangeType(kv[1], f.FieldType)); }
int sh = int.Parse(Environment.GetEnvironmentVariable("SH") ?? "0"), of = int.Parse(Environment.GetEnvironmentVariable("OF") ?? "1");
double worst = 0; int seed0 = PlanSearch.Seed;
for (int i = sh; i < count; i += of)
{
    var (st, calls) = Gen.Make(i);
    Console.WriteLine($"B {i} {Gen.Baseline(st, calls)}");
    for (int s = 0; s < seeds; s++)
    {
        PlanSearch.Seed = seed0 + s;
        var t = Process.GetCurrentProcess().TotalProcessorTime;
        var plan = new DayPlanner().Plan(st, calls);
        var dt = (Process.GetCurrentProcess().TotalProcessorTime - t).TotalSeconds;
        worst = Math.Max(worst, dt);
        Console.WriteLine($"R {i} {Gen.Cost(st, calls, plan)} {calls.Count - plan.Count} {dt:F2} {PlanSearch.Iterations}");
    }
}
Console.WriteLine($"T {worst:F2}");

p='/private/tmp/slackwater/runs/20261226T100003-s5-high-64203d/work/src/SlackWater.Domain/PlanSearch.cs'
s=open(p).read()
def r(a,b):
    global s
    assert s.count(a)==1,a; s=s.replace(a,b)
r("    private const int SlotOverhead = 20;\n","    private const int ChangeOverhead = 50;\n    private const int SlotOverhead = 20;\n")
r("        _work += _problem.CallCount;\n","        _work += _problem.CallCount + ChangeOverhead;\n")
r("200_000_000","220_000_000")
open(p,'w').write(s)

import re,os,glob,shutil
R='/private/tmp/slackwater/runs/20261226T100003-s5-high-64203d/work/'
S=R+'src/SlackWater.Domain/'; D=R+'bench-tmp/copy/'
def edit(f,*rs):
    s=open(S+f).read()
    for a,b in rs:
        assert a in s,(f,a); s=s.replace(a,b)
    open(S+f,'w').write(s)
if not os.path.exists(R+'bench-tmp/fixed1'):
    edit('ConflictTables.cs',('inbound.Select(clocks.IndexOf)','inbound.Select(clock => clocks.IndexOf(clock))'),('outbound.Select(clocks.IndexOf)','outbound.Select(clock => clocks.IndexOf(clock))'))
    edit('PlanSearch.cs',('kind == 0 ? _random.Next(OtherBerth)','kind == 0 ? _random.Next()'))
    open(R+'bench-tmp/fixed1','w').close()
os.makedirs(D,exist_ok=True)
for f in glob.glob(S+'*.cs'):
    s=open(f).read()
    if f.endswith('PlanSearch.cs'):
        s=re.sub(r'private const (long|int|double) (\w+)',r'public static \1 \2',s).replace('internal sealed class PlanSearch','public sealed class PlanSearch').replace('public PlanSearch(DayProblem','internal PlanSearch(DayProblem').replace('public DraftPlan','internal DraftPlan')
        s=s.replace('            var temperature','            Iterations++;\n            var temperature').replace('    private DraftPlan _current;','    public static long Iterations;\n    private DraftPlan _current;')
    open(D+os.path.basename(f),'w').write(s)

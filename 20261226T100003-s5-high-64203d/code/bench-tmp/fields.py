import re
S='/private/tmp/slackwater/runs/20261226T100003-s5-high-64203d/work/src/SlackWater.Domain/'
def rw(f,g):
    s=open(S+f).read(); t=g(s); assert s!=t; open(S+f,'w').write(t)
fld=lambda s: re.sub(r'public (int\[\]|ulong\[\]|int|ConflictTables) (\w+) \{ get; \}',r'public readonly \1 \2;',s)
def problem(s):
    s=fld(s)
    s=s.replace('''    private static readonly TimeSpan Step = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan LeaveOutDelay = TimeSpan.FromMinutes(4320);
''','''    public const int LeaveOutSteps = 4320 / StepMinutes;
    private const int StepMinutes = 5;
    private static readonly TimeSpan Step = TimeSpan.FromMinutes(StepMinutes);
''')
    s=s.replace('''    public static int LeaveOutSteps { get; } = (int)(LeaveOutDelay / Step);

''','')
    s=s.replace('''    public int CallCount => _calls.Count;

    public int BerthCount => _berths.Count;
''','''    public readonly int CallCount;

    public readonly int BerthCount;
''')
    s=s.replace('''        _berths = [.. state''','''        CallCount = calls.Count;
        BerthCount = state.Berths.Count;
        _berths = [.. state''')
    return s
def tables(s):
    return fld(s).replace("/// The tables are flat arrays because the search reads them millions of times.","/// The search reads the tables millions of times, so they are flat arrays in fields: a Debug build does not inline properties.")
rw('DayProblem.cs',problem); rw('ConflictTables.cs',tables)
